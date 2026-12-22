using System.Text.Json;
using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using ReceiptFish.Web.Components;
using ReceiptFish.Web.Infrastructure.Storage;

namespace ReceiptFish.LiveUploadHarness;

public static class SignedLengthProbeRecovery
{
    public static void Validate(SignedLengthProbeManifest? manifest, string runId, string bucket, string serviceUrl, DateTimeOffset now, bool inspectOnly)
    {
        if (!RecoveryValidation.IsRunId(runId) || manifest is null || manifest.RunId != runId ||
            string.IsNullOrWhiteSpace(bucket) || manifest.Bucket != bucket ||
            string.IsNullOrWhiteSpace(serviceUrl) || manifest.ServiceUrl != serviceUrl.Trim() ||
            manifest.Objects is null || !manifest.Objects.SequenceEqual(SignedLengthProbe.CreateObjects(runId)) ||
            manifest.ExpiresUtc == default)
            throw new InvalidOperationException("The recovery manifest does not match the test run and configured storage.");
        if (!inspectOnly && manifest.ExpiresUtc.AddMinutes(5) > now)
            throw new InvalidOperationException("The signed URL expiry and recovery grace period have not elapsed.");
    }

    public static async Task<string?[]> InspectAsync(IAmazonS3 storage, string bucket, string runId, CancellationToken cancellationToken = default)
    {
        var objects = SignedLengthProbe.CreateObjects(runId);
        var versions = new string?[objects.Length];
        for (var i = 0; i < objects.Length; i++)
        {
            var item = objects[i];
            var response = await storage.ListVersionsAsync(new ListVersionsRequest { BucketName = bucket, Prefix = item.Key }, cancellationToken);
            versions[i] = SignedLengthProbeSafety.SelectVersion(response, item.Key);
            if (versions[i] is null)
                await OwnedObjectCleaner.EnsureAbsentAsync(storage, bucket, item.Key, cancellationToken);
            else
                await OwnedObjectCleaner.VerifyAsync(storage, bucket, item.Key, versions[i]!, SignedLengthProbe.TestBytes(runId, item), cancellationToken);
        }
        return versions;
    }

    public static async Task DeleteInspectedAsync(IAmazonS3 storage, string bucket, string runId, string?[] versions, CancellationToken cancellationToken = default)
    {
        var objects = SignedLengthProbe.CreateObjects(runId);
        if (versions.Length != objects.Length) throw new InvalidOperationException("The inspected versions are incomplete.");
        for (var i = 0; i < objects.Length; i++)
        {
            var item = objects[i];
            if (versions[i] is null)
                await OwnedObjectCleaner.EnsureAbsentAsync(storage, bucket, item.Key, cancellationToken);
            else
                await OwnedObjectCleaner.DeleteAsync(storage, bucket, item.Key, versions[i]!, SignedLengthProbe.TestBytes(runId, item), cancellationToken);
        }
    }

    public static async Task<int> RunAsync(string root, string runId, bool inspectOnly)
    {
        if (!RecoveryValidation.IsRunId(runId) || !File.Exists(Path.Combine(root, "ReceiptFish", "ReceiptFish.csproj")))
        {
            Console.WriteLine("Recovery requires a lowercase 32-character test run ID and the solution directory.");
            return 2;
        }
        var phase = "manifest and configuration";
        try
        {
            var manifestPath = Path.Combine(Path.GetTempPath(), $"ReceiptFishSizeProbe_{runId}.json");
            var manifest = JsonSerializer.Deserialize<SignedLengthProbeManifest>(await File.ReadAllTextAsync(manifestPath));
            var webDirectory = Path.Combine(root, "ReceiptFish");
            var configuration = new ConfigurationBuilder().SetBasePath(webDirectory)
                .AddJsonFile("appsettings.json", optional: false).AddJsonFile("appsettings.Development.json", optional: true)
                .AddUserSecrets(typeof(App).Assembly, optional: true).AddEnvironmentVariables().Build();
            var options = configuration.GetSection(BackblazeStorageOptions.SectionName).Get<BackblazeStorageOptions>()
                ?? throw new InvalidOperationException("Storage configuration is missing.");
            Validate(manifest, runId, options.BucketName, options.ServiceUrl, DateTimeOffset.UtcNow, inspectOnly);
            using var storage = BackblazeClientFactory.Create(Options.Create(options));
            phase = "read-only exact-key verification";
            var versions = await InspectAsync(storage, options.BucketName, runId);
            Console.WriteLine($"Verified {versions.Count(x => x is not null)} matching test object version(s); other test keys are absent.");
            if (inspectOnly)
            {
                Console.WriteLine("Inspection complete; nothing was deleted.");
                return 0;
            }
            phase = "exact-version cleanup";
            await DeleteInspectedAsync(storage, options.BucketName, runId, versions);
            File.Delete(manifestPath);
            Console.WriteLine("Verified test versions were deleted and their absence confirmed; the recovery manifest was removed.");
            return 0;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Recovery stopped during {phase} ({ex.GetType().Name}); details are suppressed. Preserve the manifest and do not delete unrelated data.");
            return 1;
        }
    }
}
