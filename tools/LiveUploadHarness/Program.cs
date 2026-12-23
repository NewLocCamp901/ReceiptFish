using System.Diagnostics;
using System.Text;
using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.AspNetCore.Identity;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Microsoft.Playwright;
using ReceiptFish.LiveUploadHarness;
using ReceiptFish.Web.Application.Uploads;
using ReceiptFish.Web.Components;
using ReceiptFish.Web.Infrastructure.Identity;
using ReceiptFish.Web.Infrastructure.Persistence;
using ReceiptFish.Web.Infrastructure.Persistence.Entities;
using ReceiptFish.Web.Infrastructure.Persistence.Enums;
using ReceiptFish.Web.Infrastructure.Storage;

if (args.Length == 2 && (args[0] == "--recover" || args[0] == "--inspect-recovery"))
{
    return await RecoveryRunner.RunAsync(Directory.GetCurrentDirectory(), args[1], args[0] == "--inspect-recovery");
}

if (args.Length == 2 && (args[0] == "--recover-size-probe" || args[0] == "--inspect-size-probe"))
{
    return await SignedLengthProbeRecovery.RunAsync(Directory.GetCurrentDirectory(), args[1], args[0] == "--inspect-size-probe");
}

if (args.Length == 1 && args[0] == "--probe-signed-length")
{
    return await SignedLengthProbe.RunAsync(Directory.GetCurrentDirectory());
}

if (args.Length == 1 && args[0] == "--check-size-probe-browser")
{
    return await SignedLengthProbe.CheckBrowserAsync();
}

if (args.Length == 1 && args[0] == "--check-size-probe-transport")
{
    return await SignedLengthTransportCheck.RunAsync();
}

if (args.Length == 1 && args[0] == "--check-browser")
{
    try
    {
        using var playwright = await Playwright.CreateAsync();
        await using var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Channel = "msedge", Headless = true });
        var page = await browser.NewPageAsync();
        await page.SetContentAsync("<title>ReceiptFish browser check</title>");
        if (await page.TitleAsync() != "ReceiptFish browser check") return 1;
        Console.WriteLine("Isolated headless Edge browser check passed; no storage or database was accessed.");
        return 0;
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Browser check failed ({ex.GetType().Name}).");
        return 1;
    }
}

var localCheck = args.Length == 1 && args[0] == "--check-local";
var offlineUpload = args.Length == 1 && args[0] == "--check-offline-upload";
var offline = localCheck || offlineUpload;
var storageCheck = args.Length == 1 && args[0] == "--check-storage";
if (!offline && !storageCheck && (args.Length != 1 || args[0] != "--live"))
{
    Console.WriteLine("Use --check-browser, --check-local, --check-offline-upload, or --check-storage for checks. Run with --live only after authorizing the configured isolated bucket.");
    return 2;
}

var root = Directory.GetCurrentDirectory();
var webDirectory = Path.Combine(root, "ReceiptFish");
if (!File.Exists(Path.Combine(webDirectory, "ReceiptFish.csproj")))
{
    Console.WriteLine("Run the harness from the solution directory.");
    return 2;
}

var runId = Guid.NewGuid().ToString("N");
var databaseName = $"ReceiptFishLiveUpload_{runId}";
var connectionString = $"Server=(localdb)\\MSSQLLocalDB;Database={databaseName};Trusted_Connection=True;MultipleActiveResultSets=false;TrustServerCertificate=True";
var contextOptions = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(connectionString).Options;
var email = $"{runId}@receiptfish.invalid";
var password = $"Test1!{Guid.NewGuid():N}";
var fileName = $"receiptfish-live-{runId}.png";
var bytes = Convert.FromBase64String("iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+/a9sAAAAASUVORK5CYII=")
    .Concat(Encoding.ASCII.GetBytes(runId)).ToArray();
var tempDirectory = Path.Combine(Path.GetTempPath(), $"ReceiptFishLiveUpload_{runId}");
var filePath = Path.Combine(tempDirectory, fileName);
var databaseCreated = false;
var browserUploadStarted = false;
var completed = false;
var cleaned = false;
var serverStopped = true;
var phase = "configuration";
Process? server = null;
IAmazonS3? storage = null;
string? bucket = null;
long accountId = 0;
long companyId = 0;
string? userId = null;
OfflineObjectStore? offlineStore = null;

if (!storageCheck) Console.WriteLine($"Temporary LocalDB database: {databaseName}");
try
{
    BackblazeStorageOptions options;
    if (offline)
    {
        if (offlineUpload) offlineStore = await OfflineObjectStore.StartAsync();
        options = new BackblazeStorageOptions
        {
            ServiceUrl = offlineStore?.ServiceUrl ?? "https://example.invalid", Region = "test", BucketName = "offline-test",
            ApplicationKeyId = "offline", ApplicationKey = "offline"
        };
    }
    else
    {
        var configuration = new ConfigurationBuilder()
            .SetBasePath(webDirectory)
            .AddJsonFile("appsettings.json", optional: false)
            .AddJsonFile("appsettings.Development.json", optional: true)
            .AddUserSecrets(typeof(App).Assembly, optional: true)
            .AddEnvironmentVariables()
            .Build();
        options = configuration.GetSection(BackblazeStorageOptions.SectionName).Get<BackblazeStorageOptions>()
            ?? throw new InvalidOperationException("Storage configuration is missing.");
    }
    bucket = options.BucketName;
    storage = BackblazeClientFactory.Create(Options.Create(options));
    if (!offline)
    {
        phase = "storage version-list preflight";
        await storage.ListVersionsAsync(new ListVersionsRequest { BucketName = bucket, Prefix = $"receiptfish-preflight-{runId}", MaxKeys = 1 });
        phase = "storage CORS preflight";
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(15) };
        foreach (var origin in new[] { "http://localhost:5175", "https://localhost:7285" })
        {
            using var request = new HttpRequestMessage(HttpMethod.Options,
                new Uri($"{options.ServiceUrl.Trim().TrimEnd('/')}/{Uri.EscapeDataString(bucket)}/cors-{runId}"));
            request.Headers.TryAddWithoutValidation("Origin", origin);
            request.Headers.TryAddWithoutValidation("Access-Control-Request-Method", "PUT");
            request.Headers.TryAddWithoutValidation("Access-Control-Request-Headers", "content-type");
            using var response = await client.SendAsync(request);
            if (!response.IsSuccessStatusCode ||
                !response.Headers.TryGetValues("Access-Control-Allow-Origin", out var origins) || !origins.Contains(origin) ||
                !response.Headers.TryGetValues("Access-Control-Allow-Methods", out var methods) || !methods.Any(x => x.Split(',').Any(y => y.Trim().Equals("PUT", StringComparison.OrdinalIgnoreCase))) ||
                !response.Headers.TryGetValues("Access-Control-Allow-Headers", out var headers) || !headers.Any(x => x.Split(',').Any(y => y.Trim().Equals("content-type", StringComparison.OrdinalIgnoreCase))))
                throw new InvalidOperationException("Storage CORS preflight failed.");
        }
        Console.WriteLine("Version listing and browser CORS preflights passed for both local origins.");
    }
    if (storageCheck)
    {
        Console.WriteLine("Read-only storage check completed; no database or object was created.");
        return 0;
    }

    phase = "temporary database setup";
    Directory.CreateDirectory(tempDirectory);
    await File.WriteAllBytesAsync(filePath, bytes);
    await using (var master = new SqlConnection("Server=(localdb)\\MSSQLLocalDB;Database=master;Trusted_Connection=True;TrustServerCertificate=True"))
    {
        await master.OpenAsync();
        await using var createDatabase = new SqlCommand($"CREATE DATABASE [{databaseName}]", master);
        await createDatabase.ExecuteNonQueryAsync();
        databaseCreated = true;
    }
    await using (var db = new AppDbContext(contextOptions))
    {
        await db.Database.MigrateAsync();
        var now = DateTimeOffset.UtcNow;
        var account = new Account { Name = "Live upload test", FirmName = "Test", SubscriptionStatus = "Active", CreatedUtc = now, UpdatedUtc = now };
        db.Accounts.Add(account);
        await db.SaveChangesAsync();
        var company = new Company { AccountId = account.AccountId, Name = "Live upload test", IsActive = true, CreatedUtc = now, UpdatedUtc = now };
        var user = new ApplicationUser
        {
            Id = Guid.NewGuid().ToString(), AccountId = account.AccountId, UserName = email,
            NormalizedUserName = email.ToUpperInvariant(), Email = email, NormalizedEmail = email.ToUpperInvariant(),
            EmailConfirmed = true, RoleType = RoleType.Accountant, DisplayName = "Live upload test",
            IsActive = true, CreatedUtc = now, UpdatedUtc = now
        };
        user.PasswordHash = new PasswordHasher<ApplicationUser>().HashPassword(user, password);
        db.Companies.Add(company);
        db.Users.Add(user);
        await db.SaveChangesAsync();
        db.UserPermissionScopes.Add(new UserPermissionScope
        {
            AccountId = account.AccountId, UserId = user.Id, ScopeType = PermissionScopeType.Company,
            ScopeCompanyId = company.CompanyId, IsAdministrator = true, CanRead = true, CanWrite = true,
            CanDelete = true, CreatedUtc = now
        });
        await db.SaveChangesAsync();
        accountId = account.AccountId;
        companyId = company.CompanyId;
        userId = user.Id;
    }

    phase = "application startup";
    var processInfo = new ProcessStartInfo("dotnet")
    {
        WorkingDirectory = root, UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true,
        CreateNoWindow = true
    };
    foreach (var argument in new[] { "run", "--project", Path.Combine(webDirectory, "ReceiptFish.csproj"), "--no-launch-profile", "--no-build" })
        processInfo.ArgumentList.Add(argument);
    processInfo.Environment["ASPNETCORE_ENVIRONMENT"] = "Development";
    processInfo.Environment["DOTNET_ENVIRONMENT"] = "Development";
    processInfo.Environment.Remove("URLS");
    processInfo.Environment.Remove("DOTNET_URLS");
    processInfo.Environment["ASPNETCORE_URLS"] = "https://localhost:7285";
    processInfo.Environment.Remove("ConnectionStrings:DefaultConnection");
    processInfo.Environment["ConnectionStrings__DefaultConnection"] = connectionString;
    processInfo.Environment["BootstrapAdmin__Enabled"] = "false";
    foreach (var (name, value) in new Dictionary<string, string>
    {
        ["ServiceUrl"] = options.ServiceUrl, ["Region"] = options.Region, ["BucketName"] = options.BucketName,
        ["ApplicationKeyId"] = options.ApplicationKeyId, ["ApplicationKey"] = options.ApplicationKey
    })
    {
        processInfo.Environment.Remove($"Backblaze:{name}");
        processInfo.Environment[$"Backblaze__{name}"] = value;
    }
    var listening = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
    server = Process.Start(processInfo) ?? throw new InvalidOperationException("Could not start the test application.");
    serverStopped = false;
    server.OutputDataReceived += (_, e) =>
    {
        if (e.Data?.Contains("Now listening on: https://localhost:7285", StringComparison.Ordinal) == true)
            listening.TrySetResult();
    };
    server.ErrorDataReceived += (_, _) => { };
    server.BeginOutputReadLine();
    server.BeginErrorReadLine();
    if (await Task.WhenAny(listening.Task, server.WaitForExitAsync(), Task.Delay(TimeSpan.FromSeconds(30))) != listening.Task || server.HasExited)
        throw new InvalidOperationException("The test application did not bind the required local origin.");
    using (var client = new HttpClient(new HttpClientHandler { ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator }))
    {
        client.Timeout = TimeSpan.FromSeconds(2);
        var ready = false;
        for (var attempt = 0; attempt < 30 && !ready; attempt++)
        {
            if (server.HasExited) throw new InvalidOperationException("The test application exited before becoming ready.");
            try { ready = (await client.GetAsync("https://localhost:7285/login")).IsSuccessStatusCode; }
            catch (HttpRequestException) { }
            catch (TaskCanceledException) { }
            if (!ready) await Task.Delay(1000);
        }
        if (!ready) throw new InvalidOperationException("The test application did not become ready.");
    }

    if (!offline)
    {
        phase = "missing-object check";
        await using var db = new AppDbContext(contextOptions);
        var fileStorage = new BackblazeFileStorageService(storage, Options.Create(options));
        var uploads = new UploadsService(db, fileStorage);
        var missing = await uploads.CreateUploadIntentAsync(new CreateUploadIntentRequest(accountId, companyId, userId, fileName, "image/png", bytes.Length, runId));
        try
        {
            await uploads.FinalizeUploadAsync(new FinalizeUploadRequest(accountId, companyId, userId, fileName, "image/png", bytes.Length, missing.ObjectKey, runId));
            throw new InvalidOperationException("Finalization unexpectedly succeeded without an uploaded object.");
        }
        catch (InvalidOperationException ex) when (ex.Message == "The uploaded file could not be verified.") { }
        if (await db.Images.AnyAsync()) throw new InvalidOperationException("The missing-object check created an image.");
        Console.WriteLine("Missing-object finalization was rejected.");
    }

    phase = "browser login and upload";
    using (var playwright = await Playwright.CreateAsync())
    await using (var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions { Channel = "msedge", Headless = true }))
    {
        var browserContext = await browser.NewContextAsync();
        var page = await browserContext.NewPageAsync();
        if (localCheck)
        {
            page.Response += (_, response) =>
            {
                var uri = new Uri(response.Url);
                if (uri.Host == "localhost" && (uri.AbsolutePath.Contains("blazor", StringComparison.OrdinalIgnoreCase) ||
                    uri.AbsolutePath.Contains("DashboardUpload", StringComparison.Ordinal)))
                    Console.WriteLine($"Local resource {uri.AbsolutePath}: HTTP {response.Status}");
            };
            page.PageError += (_, _) => Console.WriteLine("A browser script error occurred during the offline check.");
        }
        phase = "login page navigation";
        await page.GotoAsync("https://localhost:7285/login");
        phase = "login form input";
        await page.Locator("input[name='model.Email']").FillAsync(email);
        await page.Locator("input[name='model.Password']").FillAsync(password);
        var interactive = page.WaitForResponseAsync(response =>
        {
            var uri = new Uri(response.Url);
            return uri.Host == "localhost" && uri.AbsolutePath.Contains("/DashboardUpload.", StringComparison.Ordinal) &&
                uri.AbsolutePath.EndsWith(".razor.js", StringComparison.Ordinal) && response.Ok;
        });
        phase = "login submission";
        await page.GetByRole(AriaRole.Button, new() { Name = "Login" }).ClickAsync();
        phase = "login redirect";
        await page.WaitForURLAsync("**/dashboard/upload");
        phase = "interactive upload module";
        await interactive;
        phase = "upload form input";
        await page.Locator("input[type=number]").FillAsync(companyId.ToString());
        await page.Locator("textarea").FillAsync(runId);
        await page.Locator("textarea").BlurAsync();
        if (!localCheck)
        {
            phase = "browser file selection";
            browserUploadStarted = true;
            await page.Locator("input[type=file]").SetInputFilesAsync(filePath);
            phase = "browser upload success message";
            var successMessage = page.Locator("p").Filter(new() { HasText = $"Uploaded {fileName}" });
            await successMessage.WaitForAsync(new() { Timeout = 60000 });
            phase = "persisted upload verification";
            await using var db = new AppDbContext(contextOptions);
            var image = await db.Images.AsNoTracking().SingleAsync();
            var intent = await db.UploadIntents.AsNoTracking().SingleAsync(x => x.CompletedImageId == image.ImageId);
            if (image.BucketName != bucket || image.ObjectKey != intent.ObjectKey || string.IsNullOrWhiteSpace(image.StorageVersionId) || image.StorageVersionId == "null" || image.FileSizeBytes != bytes.Length || image.ContentType != "image/png")
                throw new InvalidOperationException("Persisted metadata did not match the test upload.");
            phase = "stored metadata verification";
            var stored = await new BackblazeFileStorageService(storage, Options.Create(options)).GetStoredObjectAsync(image.ObjectKey);
            if (stored is null || stored.VersionId != image.StorageVersionId || stored.FileSizeBytes != bytes.Length || stored.ContentType != image.ContentType)
                throw new InvalidOperationException("Stored metadata did not match the persisted image.");
            if (offlineUpload && (image.StorageVersionId != "offline-test-version" || !offlineStore!.Matches($"/offline-test/{image.ObjectKey}", bytes)))
                throw new InvalidOperationException("Offline storage bytes or version did not match the test upload.");
            phase = "browser version display";
            if (!(await successMessage.InnerTextAsync()).Contains($"Version {image.StorageVersionId}.", StringComparison.Ordinal))
                throw new InvalidOperationException("The upload message did not display the persisted version.");
            var uploadRow = page.Locator("tbody tr").Filter(new()
            {
                Has = page.GetByRole(AriaRole.Cell, new() { Name = fileName, Exact = true })
            });
            await uploadRow.GetByRole(AriaRole.Cell, new() { Name = image.StorageVersionId, Exact = true })
                .WaitForAsync(new() { Timeout = 10000 });
            if (offlineUpload && await page.GetByText($"Uploaded {fileName}", new() { Exact = false }).CountAsync() < 2)
                throw new InvalidOperationException("The offline fixture did not reproduce the ambiguous original locator.");
            Console.WriteLine("Browser PUT, finalization, metadata, and displayed version verified.");
        }
        else
        {
            Console.WriteLine("Offline browser sign-in and interactive upload page verified; no storage accessed.");
        }
        completed = true;
    }
}
catch (AmazonS3Exception ex)
{
    var knownCodes = new[] { "AccessDenied", "SignatureDoesNotMatch", "InvalidAccessKeyId", "InvalidToken", "AuthorizationHeaderMalformed", "NoSuchBucket", "NotImplemented", "RequestTimeTooSkewed", "InvalidRequest" };
    var code = knownCodes.Contains(ex.ErrorCode, StringComparer.Ordinal) ? ex.ErrorCode : "other or unavailable";
    Console.WriteLine($"Storage operation failed during {phase}: HTTP {(int)ex.StatusCode}, provider code {code}. Response details are suppressed.");
}
catch (Exception ex)
{
    Console.WriteLine($"Test did not complete during {phase} ({ex.GetType().Name}); details are suppressed to avoid exposing credentials or signed URLs.");
}
finally
{
    if (server is not null)
    {
        try
        {
            if (!server.HasExited) { server.Kill(entireProcessTree: true); await server.WaitForExitAsync(); }
            serverStopped = true;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"The test server could not be stopped ({ex.GetType().Name}); cleanup was refused.");
        }
        finally { server.Dispose(); }
    }
    if (databaseCreated && serverStopped && storage is not null && bucket is not null)
    {
        try
        {
            await using var db = new AppDbContext(contextOptions);
            var intents = await db.UploadIntents.AsNoTracking().ToListAsync();
            if (intents.Any(x => x.AccountId != accountId || x.CompanyId != companyId || x.ActorUserId != userId ||
                x.BucketName != bucket || x.StorageProvider != "BackblazeB2" || x.FileName != fileName || x.Notes != runId ||
                x.FileSizeBytes != bytes.Length || x.ContentType != "image/png" ||
                !x.ObjectKey.StartsWith($"accounts/{accountId}/companies/{companyId}/web/", StringComparison.Ordinal)))
                throw new InvalidOperationException("Unexpected upload intent; cleanup refused.");
            if (!offline && browserUploadStarted && !completed)
                throw new InvalidOperationException("Upload outcome is uncertain; preserve the database for recovery.");
            foreach (var intent in offline ? [] : intents)
            {
                if (intent.CompletedImageId is null)
                {
                    await OwnedObjectCleaner.EnsureAbsentAsync(storage, bucket, intent.ObjectKey);
                    continue;
                }
                var image = await db.Images.AsNoTracking().SingleAsync(x => x.ImageId == intent.CompletedImageId);
                if (image.BucketName != bucket || image.ObjectKey != intent.ObjectKey ||
                    image.AccountId != accountId || image.CompanyId != companyId || image.UploadedByUserId != userId ||
                    string.IsNullOrWhiteSpace(image.StorageVersionId))
                    throw new InvalidOperationException("The image identity did not match the test intent.");
                await OwnedObjectCleaner.DeleteAsync(storage, bucket, intent.ObjectKey, image.StorageVersionId, bytes);
            }
            await db.Database.EnsureDeletedAsync();
            cleaned = true;
            Console.WriteLine(offline
                ? "Temporary LocalDB database cleaned up; no external storage was accessed."
                : "Test-created object versions and temporary LocalDB database cleaned up.");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Cleanup was not completed ({ex.GetType().Name}). Preserve the named LocalDB database for exact-key recovery; do not delete unrelated data.");
        }
    }
    storage?.Dispose();
    if (offlineStore is not null) await offlineStore.DisposeAsync();
    try
    {
        if (Directory.Exists(tempDirectory)) Directory.Delete(tempDirectory, recursive: true);
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Temporary file cleanup failed ({ex.GetType().Name}).");
        cleaned = false;
    }
    if (databaseCreated && !cleaned) Console.WriteLine("The temporary database may have been retained for recovery; inspect only this run's records.");
}
return completed && cleaned ? 0 : 1;
