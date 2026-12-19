using Microsoft.EntityFrameworkCore;
using ReceiptFish.Web.Application.Uploads;
using ReceiptFish.Web.Infrastructure.Identity;
using ReceiptFish.Web.Infrastructure.Persistence;
using ReceiptFish.Web.Infrastructure.Persistence.Entities;
using ReceiptFish.Web.Infrastructure.Persistence.Enums;
using Xunit;

namespace ReceiptFish.Tests;

public sealed class VerifiedUploadSqlServerTests
{
    [Fact]
    public async Task VerifiedUpload_PersistsIntentVersionAndPointsAndRejectsMissingObject()
    {
        var connectionString = $"Server=(localdb)\\mssqllocaldb;Database=ReceiptFishVerifiedUpload_{Guid.NewGuid():N};Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True";
        try
        {
            await using var context = CreateContext(connectionString);
            await context.Database.MigrateAsync();
            var now = DateTimeOffset.UtcNow;
            var account = new Account { Name = "Upload test", FirmName = "Test firm", SubscriptionStatus = "Active", CreatedUtc = now, UpdatedUtc = now };
            context.Accounts.Add(account);
            await context.SaveChangesAsync();
            var company = new Company { AccountId = account.AccountId, Name = "Test company", IsActive = true, CreatedUtc = now, UpdatedUtc = now };
            var user = new ApplicationUser { Id = Guid.NewGuid().ToString(), AccountId = account.AccountId, RoleType = RoleType.Accountant, DisplayName = "Test user", IsActive = true, UserName = "upload@test.invalid", CreatedUtc = now, UpdatedUtc = now };
            context.Companies.Add(company);
            context.Users.Add(user);
            await context.SaveChangesAsync();
            context.UserPermissionScopes.Add(new UserPermissionScope
            {
                AccountId = account.AccountId, UserId = user.Id, ScopeType = PermissionScopeType.Company,
                ScopeCompanyId = company.CompanyId, CanRead = true, CanWrite = true, CreatedUtc = now
            });
            await context.SaveChangesAsync();

            var storage = new FakeStorage();
            var service = new UploadsService(context, storage);
            var intent = await service.CreateUploadIntentAsync(new CreateUploadIntentRequest(
                account.AccountId, company.CompanyId, user.Id, "receipt.pdf", "application/pdf", 1024, "test"));
            var request = new FinalizeUploadRequest(account.AccountId, company.CompanyId, user.Id,
                "receipt.pdf", "application/pdf", 1024, intent.ObjectKey, "test");
            await Assert.ThrowsAsync<InvalidOperationException>(() => service.FinalizeUploadAsync(request));
            Assert.Empty(await context.Images.ToListAsync());
            Assert.Empty(await context.UploadPointsMonthlies.ToListAsync());

            storage.Stored = new StoredObjectInfo("BackblazeB2", "test-bucket", intent.ObjectKey, "version-1", 1024, "application/pdf");
            var result = await service.FinalizeUploadAsync(request);
            Assert.NotNull(result);
            Assert.Equal(result.ImageId, (await service.FinalizeUploadAsync(request))?.ImageId);
            context.ChangeTracker.Clear();
            var image = await context.Images.SingleAsync();
            Assert.Equal("version-1", image.StorageVersionId);
            Assert.Equal(image.ImageId, (await context.UploadIntents.SingleAsync()).CompletedImageId);
            Assert.Equal(image.ImageId, (await context.ImageAccessRules.SingleAsync()).ImageId);
            Assert.Equal(1, (await context.UploadPointsMonthlies.SingleAsync()).PointsTotal);

            var deniedCompany = new Company { AccountId = account.AccountId, Name = "Other company", IsActive = true, CreatedUtc = now, UpdatedUtc = now };
            context.Companies.Add(deniedCompany);
            await context.SaveChangesAsync();
            context.Images.Add(new Image
            {
                AccountId = account.AccountId, CompanyId = deniedCompany.CompanyId, UploadedByUserId = user.Id,
                FileName = "other.pdf", ContentType = "application/pdf", FileSizeBytes = 1,
                ObjectKey = "other-key", BucketName = "test-bucket", InputText = "", MetadataJson = "{}",
                UploadedUtc = now, CreatedUtc = now, UpdatedUtc = now
            });
            await context.SaveChangesAsync();
            var visible = await service.ListRecentUploadsAsync(account.AccountId, null, user.Id);
            Assert.Equal(image.ImageId, Assert.Single(visible).ImageId);
        }
        finally
        {
            await using var cleanup = CreateContext(connectionString);
            await cleanup.Database.EnsureDeletedAsync();
        }
    }

    private static AppDbContext CreateContext(string connectionString) =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(connectionString).Options);

    private sealed class FakeStorage : IVerifiedFileStorageService
    {
        public StoredObjectInfo? Stored { get; set; }

        public Task<CreateUploadUrlResult> CreateUploadUrlAsync(long accountId, long companyId,
            string fileName, string contentType, CancellationToken cancellationToken = default) =>
            Task.FromResult(new CreateUploadUrlResult("BackblazeB2", "test-bucket",
                $"accounts/{accountId}/companies/{companyId}/{Guid.NewGuid():N}",
                "https://example.test/upload", DateTimeOffset.UtcNow.AddMinutes(5)));

        public Task<StoredObjectInfo?> GetStoredObjectAsync(string objectKey, CancellationToken cancellationToken = default) =>
            Task.FromResult(Stored);
    }
}
