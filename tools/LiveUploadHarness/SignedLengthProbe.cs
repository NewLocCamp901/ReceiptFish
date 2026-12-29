using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Xml;
using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Microsoft.Playwright;
using ReceiptFish.Web.Components;
using ReceiptFish.Web.Infrastructure.Storage;

namespace ReceiptFish.LiveUploadHarness;

public sealed record SignedLengthProbeObject(string Key, int Size, int CaseNumber)
{
    public int ProbeVersion { get; init; } = SignedLengthProbe.LegacyProbeVersion;
}
public sealed record SignedLengthProbeManifest(string RunId, string Bucket, string ServiceUrl, DateTimeOffset ExpiresUtc, SignedLengthProbeObject[] Objects);
public sealed record SignedLengthProbeResponse(int Status, string? Code);
public sealed class SignedLengthResponseReadException(int status) : Exception("The probe response body could not be read.")
{
    public int Status { get; } = status;
}

public static class SignedLengthProbe
{
    public const int LegacyProbeVersion = 1;
    public const int CurrentProbeVersion = 2;
    public const int SignedLength = 1024;
    private const int LegacyOversizedLength = 5 * 1024 * 1024 + 1;
    public const int CurrentOversizedLength = 10 * 1024 * 1024 + 1;

    public static SignedLengthProbeObject[] CreateObjects(string runId) => CreateObjects(runId, CurrentProbeVersion);

    public static SignedLengthProbeObject[] CreateObjects(string runId, int probeVersion)
    {
        if (!RecoveryValidation.IsRunId(runId)) throw new ArgumentException("Invalid test run ID.", nameof(runId));
        var oversizedLength = probeVersion switch
        {
            LegacyProbeVersion => LegacyOversizedLength,
            CurrentProbeVersion => CurrentOversizedLength,
            _ => throw new ArgumentOutOfRangeException(nameof(probeVersion))
        };
        var prefix = $"receiptfish-size-probe/{runId}/";
        return [
            new SignedLengthProbeObject(prefix + "matching", SignedLength, 0) { ProbeVersion = probeVersion },
            new SignedLengthProbeObject(prefix + "mismatched", 2048, 1) { ProbeVersion = probeVersion },
            new SignedLengthProbeObject(prefix + "oversized", oversizedLength, 2) { ProbeVersion = probeVersion }
        ];
    }

    public static bool IsKnownObjectSet(string runId, IReadOnlyList<SignedLengthProbeObject>? objects) =>
        objects is not null && (objects.SequenceEqual(CreateObjects(runId, LegacyProbeVersion)) ||
            objects.SequenceEqual(CreateObjects(runId, CurrentProbeVersion)));

    public static byte[] TestBytes(string runId, SignedLengthProbeObject item)
    {
        var expected = CreateObjects(runId, item.ProbeVersion).SingleOrDefault(x => x == item)
            ?? throw new InvalidOperationException("Unexpected probe object.");
        var seed = Encoding.ASCII.GetBytes($"{runId}:{expected.CaseNumber}:");
        var bytes = new byte[expected.Size];
        for (var i = 0; i < bytes.Length; i++) bytes[i] = seed[i % seed.Length];
        return bytes;
    }

    public static string DescribeOutcome(SignedLengthProbeResponse response)
    {
        var status = response.Status is >= 100 and <= 599 ? $"HTTP {response.Status}" : "unknown HTTP status";
        return response.Code == "SignatureDoesNotMatch" ? $"{status}, signature mismatch" : status;
    }

    public static void ValidateSignedUrl(string url)
    {
        if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps)
            throw new InvalidOperationException("The probe URL is not HTTPS.");
        var fields = uri.Query.TrimStart('?').Split('&')
            .Where(x => x.StartsWith("X-Amz-SignedHeaders=", StringComparison.OrdinalIgnoreCase)).ToArray();
        if (fields.Length != 1 || !Uri.UnescapeDataString(fields[0].Split('=', 2)[1]).Split(';')
            .Contains("content-length", StringComparer.OrdinalIgnoreCase))
            throw new InvalidOperationException("The probe URL does not sign the content length.");
    }

    public static async Task<bool[]> CleanupAsync(IAmazonS3 storage, string bucket, string runId, CancellationToken cancellationToken = default)
        => await CleanupAsync(storage, bucket, runId, CurrentProbeVersion, cancellationToken);

    public static async Task<bool[]> CleanupAsync(IAmazonS3 storage, string bucket, string runId, int probeVersion, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(bucket)) throw new ArgumentException("A bucket is required.", nameof(bucket));
        var objects = CreateObjects(runId, probeVersion);
        var present = new bool[objects.Length];
        for (var i = 0; i < objects.Length; i++)
        {
            var item = objects[i];
            var response = await storage.ListVersionsAsync(new ListVersionsRequest { BucketName = bucket, Prefix = item.Key }, cancellationToken);
            var version = SignedLengthProbeSafety.SelectVersion(response, item.Key);
            if (version is null)
            {
                await OwnedObjectCleaner.EnsureAbsentAsync(storage, bucket, item.Key, cancellationToken);
                continue;
            }

            present[i] = true;
            await OwnedObjectCleaner.DeleteAsync(storage, bucket, item.Key, version, TestBytes(runId, item), cancellationToken);
        }
        return present;
    }

    public static async Task<SignedLengthProbeResponse> UploadAsync(IPage page, string url, string runId, SignedLengthProbeObject item)
    {
        if (!CreateObjects(runId).Contains(item)) throw new InvalidOperationException("Unexpected probe object.");
        var result = await page.EvaluateAsync<string>("""
            async ({ url, size, seed }) => {
                const bytes = new Uint8Array(size);
                for (let i = 0; i < size; i++) bytes[i] = seed.charCodeAt(i % seed.length);
                const response = await fetch(url, { method: 'PUT', headers: { 'Content-Type': 'application/octet-stream' },
                    body: bytes, credentials: 'omit', redirect: 'error' });
                const text = response.ok ? '' : await response.text();
                const xml = new DOMParser().parseFromString(text, 'application/xml');
                return JSON.stringify({ Status: response.status, Code: xml.querySelector('Code')?.textContent ?? null });
            }
            """, new { url, size = item.Size, seed = $"{runId}:{item.CaseNumber}:" });
        return JsonSerializer.Deserialize<SignedLengthProbeResponse>(result)
            ?? throw new InvalidOperationException("The probe response was missing.");
    }

    public static async Task<SignedLengthProbeResponse> UploadMismatchedAsync(HttpClient client, string url, string runId, SignedLengthProbeObject item)
    {
        ValidateSignedUrl(url);
        if (item.CaseNumber == 0 || !CreateObjects(runId).Contains(item))
            throw new InvalidOperationException("A mismatched test object is required.");
        using var request = new HttpRequestMessage(HttpMethod.Put, url);
        request.Content = new ByteArrayContent(TestBytes(runId, item));
        request.Content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
        string? code = null;
        if (!response.IsSuccessStatusCode)
        {
            try
            {
                using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(30));
                await using var stream = await response.Content.ReadAsStreamAsync(deadline.Token);
                var buffer = new byte[65537];
                var length = 0;
                while (length < buffer.Length)
                {
                    var read = await stream.ReadAsync(buffer.AsMemory(length), deadline.Token);
                    if (read == 0) break;
                    length += read;
                }
                if (length == buffer.Length) return new SignedLengthProbeResponse((int)response.StatusCode, null);
                using var content = new MemoryStream(buffer, 0, length, writable: false);
                using var reader = XmlReader.Create(content, new XmlReaderSettings
                {
                    Async = true, DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = 65536
                });
                while (await reader.ReadAsync())
                {
                    if (reader.NodeType != XmlNodeType.Element || reader.LocalName != "Code") continue;
                    if (await reader.ReadElementContentAsStringAsync() == "SignatureDoesNotMatch") code = "SignatureDoesNotMatch";
                    break;
                }
            }
            catch (XmlException)
            {
                code = null;
            }
            catch (Exception ex) when (ex is IOException or HttpRequestException or OperationCanceledException)
            {
                throw new SignedLengthResponseReadException((int)response.StatusCode);
            }
        }
        return new SignedLengthProbeResponse((int)response.StatusCode, code);
    }

    public static async Task<int> CheckBrowserAsync()
    {
        const string runId = "0123456789abcdef0123456789abcdef";
        try
        {
            var objects = CreateObjects(runId);
            var seen = new bool[objects.Length];
            var valid = true;
            using var playwright = await Playwright.CreateAsync();
            await using var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Channel = "msedge", Headless = true });
            var context = await browser.NewContextAsync();
            await context.RouteAsync("**/*", async route =>
            {
                if (route.Request.Url == "https://localhost:7285/probe")
                {
                    await route.FulfillAsync(new RouteFulfillOptions { Status = 200, ContentType = "text/html", Body = "<!doctype html><title>Probe</title>" });
                    return;
                }
                var uri = new Uri(route.Request.Url);
                var headers = new Dictionary<string, string>
                {
                    ["Access-Control-Allow-Origin"] = "https://localhost:7285",
                    ["Access-Control-Allow-Methods"] = "PUT",
                    ["Access-Control-Allow-Headers"] = "content-type"
                };
                if (uri.Host == "probe.invalid" && route.Request.Method == "OPTIONS")
                {
                    await route.FulfillAsync(new RouteFulfillOptions { Status = 204, Headers = headers });
                    return;
                }
                if (uri.Host != "probe.invalid" || route.Request.Method != "PUT" ||
                    !int.TryParse(uri.AbsolutePath.Trim('/'), out var index) || index < 0 || index >= objects.Length || seen[index])
                {
                    valid = false;
                    await route.FulfillAsync(new RouteFulfillOptions { Status = 400, Headers = headers });
                    return;
                }
                seen[index] = true;
                var actual = route.Request.PostDataBuffer;
                valid &= actual is not null && actual.AsSpan().SequenceEqual(TestBytes(runId, objects[index]));
                await route.FulfillAsync(new RouteFulfillOptions
                {
                    Status = index == 0 ? 200 : 403, Headers = headers, ContentType = "application/xml",
                    Body = index == 0 ? "" : "<Error><Code>SignatureDoesNotMatch</Code></Error>"
                });
            });
            var page = await context.NewPageAsync();
            await page.GotoAsync("https://localhost:7285/probe");
            var responses = new List<SignedLengthProbeResponse>();
            foreach (var item in objects) responses.Add(await UploadAsync(page, $"https://probe.invalid/{item.CaseNumber}", runId, item));
            await browser.CloseAsync();
            if (!valid || seen.Any(x => !x) || responses[0].Status != 200 ||
                responses.Skip(1).Any(x => x.Status != 403 || x.Code != "SignatureDoesNotMatch"))
                throw new InvalidOperationException("Offline browser probe did not match the expected requests.");
            Console.WriteLine("Offline browser size-probe requests and bytes verified; no external storage was accessed.");
            return 0;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Offline browser size-probe check failed ({ex.GetType().Name}): {ex.Message}");
            return 1;
        }
    }

    public static async Task<int> RunAsync(string root)
    {
        var webDirectory = Path.Combine(root, "ReceiptFish");
        if (!File.Exists(Path.Combine(webDirectory, "ReceiptFish.csproj")))
        {
            Console.WriteLine("Run the probe from the solution directory.");
            return 2;
        }

        var runId = Guid.NewGuid().ToString("N");
        var manifestPath = Path.Combine(Path.GetTempPath(), $"ReceiptFishSizeProbe_{runId}.json");
        var phase = "configuration";
        var manifestCreated = false;
        try
        {
            var configuration = new ConfigurationBuilder().SetBasePath(webDirectory)
                .AddJsonFile("appsettings.json", optional: false).AddJsonFile("appsettings.Development.json", optional: true)
                .AddUserSecrets(typeof(App).Assembly, optional: true).AddEnvironmentVariables().Build();
            var options = configuration.GetSection(BackblazeStorageOptions.SectionName).Get<BackblazeStorageOptions>()
                ?? throw new InvalidOperationException("Storage configuration is missing.");
            using var storage = BackblazeClientFactory.Create(Options.Create(options));
            var objects = CreateObjects(runId);
            phase = "read-only absence checks";
            foreach (var item in objects) await OwnedObjectCleaner.EnsureAbsentAsync(storage, options.BucketName, item.Key);

            var expiresUtc = DateTimeOffset.UtcNow.AddMinutes(5);
            var manifest = new SignedLengthProbeManifest(runId, options.BucketName, options.ServiceUrl.Trim(), expiresUtc, objects);
            phase = "recovery manifest";
            await using (var stream = new FileStream(manifestPath, FileMode.CreateNew, FileAccess.Write, FileShare.None, 4096, FileOptions.WriteThrough))
            {
                await JsonSerializer.SerializeAsync(stream, manifest);
                await stream.FlushAsync();
                stream.Flush(flushToDisk: true);
            }
            manifestCreated = true;
            Console.WriteLine($"Recovery manifest: {manifestPath}");

            phase = "browser setup";
            using var playwright = await Playwright.CreateAsync();
            await using var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Channel = "msedge", Headless = true });
            var page = await browser.NewPageAsync();
            await page.RouteAsync("https://localhost:7285/probe", route => route.FulfillAsync(new RouteFulfillOptions
            {
                Status = 200, ContentType = "text/html", Body = "<!doctype html><title>ReceiptFish size probe</title>"
            }));
            await page.GotoAsync("https://localhost:7285/probe");
            using var negativeClient = new HttpClient(new HttpClientHandler { AllowAutoRedirect = false, UseCookies = false })
            {
                Timeout = TimeSpan.FromSeconds(30)
            };
            var responses = new List<SignedLengthProbeResponse>();
            foreach (var item in objects)
            {
                phase = $"upload case {item.CaseNumber + 1}";
                var request = new GetPreSignedUrlRequest
                {
                    BucketName = options.BucketName, Key = item.Key, Verb = HttpVerb.PUT,
                    ContentType = "application/octet-stream", Expires = expiresUtc.UtcDateTime
                };
                request.Headers.ContentLength = SignedLength;
                var url = await storage.GetPreSignedURLAsync(request);
                ValidateSignedUrl(url);
                var result = item.CaseNumber == 0
                    ? await UploadAsync(page, url, runId, item)
                    : await UploadMismatchedAsync(negativeClient, url, runId, item);
                responses.Add(result);
                Console.WriteLine($"Upload case {item.CaseNumber + 1}: {DescribeOutcome(result)}.");
            }
            phase = "browser shutdown";
            await browser.CloseAsync();

            phase = "exact-version cleanup";
            var present = await CleanupAsync(storage, options.BucketName, runId);
            var passed = responses[0].Status is >= 200 and < 300 && present[0] &&
                responses.Skip(1).All(x => x.Status == 403 && x.Code == "SignatureDoesNotMatch") && !present[1] && !present[2];
            File.Delete(manifestPath);
            manifestCreated = false;
            Console.WriteLine(passed
                ? "Matching browser PUT succeeded; mismatched and oversized PUTs were rejected for signature mismatch. Test versions were removed."
                : "Probe was inconclusive or did not enforce the expected length; test versions were removed. Do not rely on length enforcement.");
            return passed ? 0 : 1;
        }
        catch (Exception ex)
        {
            var classification = ex switch
            {
                SignedLengthResponseReadException responseError => $"response body interrupted after {DescribeOutcome(new(responseError.Status, null))}",
                HttpRequestException requestError => $"{ex.GetType().Name}, {requestError.HttpRequestError}",
                PlaywrightException playwrightError => SignedLengthProbeSafety.DescribePlaywrightFailure(playwrightError.Message),
                _ => ex.GetType().Name
            };
            Console.WriteLine($"Probe stopped during {phase} ({classification}); response details and signed URLs are suppressed.");
            if (manifestCreated)
                Console.WriteLine("Cleanup was not completed. Preserve the recovery manifest; stop the test browser and wait for URL expiry before investigating its exact test keys. Do not delete unrelated data.");
            return 1;
        }
    }
}
