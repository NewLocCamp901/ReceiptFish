using System.Data;
using Amazon.S3;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using ReceiptFish.Web.Components;
using ReceiptFish.Web.Infrastructure.Persistence;
using ReceiptFish.Web.Infrastructure.Storage;

namespace ReceiptFish.LiveUploadHarness;

public static class RecoveryRunner
{
    public static async Task<int> RunAsync(string root, string runId, bool inspectOnly)
    {
        if (!RecoveryValidation.IsRunId(runId) || !File.Exists(Path.Combine(root, "ReceiptFish", "ReceiptFish.csproj")))
        {
            Console.WriteLine("Recovery requires a lowercase 32-character test run ID and the solution directory.");
            return 2;
        }

        var databaseName = $"ReceiptFishLiveUpload_{runId}";
        var connectionString = new SqlConnectionStringBuilder
        {
            DataSource = @"(localdb)\MSSQLLocalDB", InitialCatalog = databaseName,
            IntegratedSecurity = true, TrustServerCertificate = true, MultipleActiveResultSets = false, Pooling = false
        }.ConnectionString;
        var contextOptions = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(connectionString).Options;
        var phase = "configuration";
        try
        {
            var configuration = new ConfigurationBuilder().SetBasePath(Path.Combine(root, "ReceiptFish"))
                .AddJsonFile("appsettings.json", optional: false).AddJsonFile("appsettings.Development.json", optional: true)
                .AddUserSecrets(typeof(App).Assembly, optional: true).AddEnvironmentVariables().Build();
            var options = configuration.GetSection(BackblazeStorageOptions.SectionName).Get<BackblazeStorageOptions>()
                ?? throw new InvalidOperationException("Storage configuration is missing.");
            using var storage = BackblazeClientFactory.Create(Options.Create(options));
            await using var db = new AppDbContext(contextOptions);
            phase = "database validation";
            await using var transaction = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable);
            var knownTables = db.Model.GetEntityTypes().Where(x => x.GetTableName() is not null)
                .Select(x => $"{x.GetSchema() ?? "dbo"}.{x.GetTableName()}").ToHashSet(StringComparer.OrdinalIgnoreCase);
            knownTables.Add("dbo.__EFMigrationsHistory");
            var tables = await db.Database.SqlQueryRaw<string>("SELECT s.name + N'.' + t.name AS [Value] FROM sys.tables AS t JOIN sys.schemas AS s ON s.schema_id = t.schema_id WHERE t.is_ms_shipped = 0").ToListAsync();
            var otherData = tables.Any(x => !knownTables.Contains(x)) ||
                await db.Roles.AnyAsync() || await db.RoleClaims.AnyAsync() || await db.UserClaims.AnyAsync() ||
                await db.UserRoles.AnyAsync() || await db.UserLogins.AnyAsync() || await db.UserTokens.AnyAsync() ||
                await db.ClientCompanyMemberships.AnyAsync() || await db.AccountantClientAccesses.AnyAsync() ||
                await db.RegistrationDrafts.AnyAsync() || await db.SubscriptionCheckoutAttempts.AnyAsync() ||
                await db.ImageRevisions.AnyAsync() || await db.RegisteredSenderMappings.AnyAsync() ||
                await db.InboundEmailMessages.AnyAsync() || await db.InboundEmailAttachments.AnyAsync() ||
                await db.InboundSmsMessages.AnyAsync() || await db.InboundSmsAttachments.AnyAsync() || await db.Settings.AnyAsync();
            var snapshot = new RecoverySnapshot(
                await db.Accounts.AsNoTracking().ToListAsync(), await db.Companies.AsNoTracking().ToListAsync(),
                await db.Users.AsNoTracking().ToListAsync(), await db.UserPermissionScopes.AsNoTracking().ToListAsync(),
                await db.UploadIntents.AsNoTracking().ToListAsync(), await db.Images.AsNoTracking().ToListAsync(),
                await db.ImageAccessRules.AsNoTracking().ToListAsync(), await db.UploadPointsMonthlies.AsNoTracking().ToListAsync(), otherData);
            var plan = RecoveryValidation.Validate(runId, options.BucketName, snapshot, DateTimeOffset.UtcNow);
            Console.WriteLine("Retained test records and expired intents verified.");
            phase = "storage verification";
            await OwnedObjectCleaner.EnsureAbsentAsync(storage, options.BucketName, plan.MissingIntent.ObjectKey);
            await OwnedObjectCleaner.VerifyAsync(storage, options.BucketName, plan.Image.ObjectKey,
                plan.Image.StorageVersionId!, RecoveryValidation.TestBytes(runId));
            Console.WriteLine("Exact test-created object version and run-specific bytes verified.");
            if (inspectOnly)
            {
                await transaction.RollbackAsync();
                Console.WriteLine("Inspection complete; no object or database was deleted.");
                return 0;
            }
            phase = "exact-version deletion";
            await OwnedObjectCleaner.DeleteAsync(storage, options.BucketName, plan.Image.ObjectKey,
                plan.Image.StorageVersionId!, RecoveryValidation.TestBytes(runId));
            Console.WriteLine("Exact test-created object version deleted and absence verified.");
            await transaction.CommitAsync();
            phase = "temporary database deletion";
            if (!await db.Database.EnsureDeletedAsync()) throw new InvalidOperationException("The test database was not deleted.");
            Console.WriteLine("Retained temporary LocalDB database deleted.");
            return 0;
        }
        catch (AmazonS3Exception ex)
        {
            Console.WriteLine($"Recovery failed during {phase}: storage returned HTTP {(int)ex.StatusCode}. Details are suppressed; retain the test database.");
            return 1;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Recovery failed during {phase} ({ex.GetType().Name}). Details are suppressed; retain the test database.");
            return 1;
        }
    }
}
