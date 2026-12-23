using Microsoft.EntityFrameworkCore;
using ReceiptFish.Web.Application.Uploads;
using ReceiptFish.Web.Infrastructure.Identity;
using ReceiptFish.Web.Infrastructure.Persistence;
using ReceiptFish.Web.Infrastructure.Persistence.Entities;
using ReceiptFish.Web.Infrastructure.Persistence.Enums;
using Xunit;

namespace ReceiptFish.Tests;

public sealed class UploadsServiceTests
{
    [Fact]
    public async Task CreateUploadIntentAsync_RejectsOversizedFile()
    {
        await using var context = CreateContext();
        var service = new UploadsService(context, new FakeFileStorageService());

        await Assert.ThrowsAsync<ArgumentException>(() => service.CreateUploadIntentAsync(new CreateUploadIntentRequest(
            1,
            1,
            "actor",
            "receipt.pdf",
            "application/pdf",
            10 * 1024 * 1024 + 1,
            null)));

        await Assert.ThrowsAsync<ArgumentException>(() => service.FinalizeUploadAsync(new FinalizeUploadRequest(
            1, 1, "actor", "receipt.pdf", "application/pdf", 10 * 1024 * 1024 + 1, "object", null)));
    }

    [Fact]
    public async Task Upload_AcceptsTenMegabytes_ThroughIntentAndFinalization()
    {
        await using var context = CreateContext();
        var accountId = await CreateAccountAsync(context, "upload-limit");
        var companyId = await CreateCompanyAsync(context, accountId, "Limit Company");
        var actor = await CreateUserAsync(context, accountId, "upload-limit", RoleType.Accountant);
        await AddCompanyScopeAsync(context, accountId, actor.Id, companyId, canWrite: true);

        var storage = new FakeFileStorageService();
        var service = new UploadsService(context, storage);
        const int size = 10 * 1024 * 1024;
        var intent = await service.CreateUploadIntentAsync(new CreateUploadIntentRequest(
            accountId, companyId, actor.Id, "receipt.pdf", "application/pdf", size, null));
        Assert.Equal(size, intent.MaxFileSizeBytes);
        storage.Store(intent, size, "application/pdf");

        var result = await service.FinalizeUploadAsync(new FinalizeUploadRequest(
            accountId, companyId, actor.Id, "receipt.pdf", "application/pdf", size, intent.ObjectKey, null));

        Assert.NotNull(result);
        Assert.Equal(size, result.FileSizeBytes);
    }

    [Fact]
    public async Task CreateUploadIntentAsync_RejectsUnsupportedContentType()
    {
        await using var context = CreateContext();
        var service = new UploadsService(context, new FakeFileStorageService());

        await Assert.ThrowsAsync<ArgumentException>(() => service.CreateUploadIntentAsync(new CreateUploadIntentRequest(
            1,
            1,
            "actor",
            "receipt.exe",
            "application/octet-stream",
            1024,
            null)));
    }

    [Fact]
    public async Task FinalizeUploadAsync_PersistsImageAndMonthlyPoints_WhenAccountantCanWrite()
    {
        await using var context = CreateContext();
        var accountId = await CreateAccountAsync(context, "upload-accountant");
        var companyId = await CreateCompanyAsync(context, accountId, "Upload Company");
        var actor = await CreateUserAsync(context, accountId, "upload-accountant", RoleType.Accountant);
        await AddCompanyScopeAsync(context, accountId, actor.Id, companyId, canWrite: true);

        var storage = new FakeFileStorageService();
        var service = new UploadsService(context, storage);
        var intent = await service.CreateUploadIntentAsync(new CreateUploadIntentRequest(
            accountId, companyId, actor.Id, "receipt.pdf", "application/pdf", 1024 * 1024, "Fuel receipt"));
        storage.Store(intent, 1024 * 1024, "application/pdf");
        var result = await service.FinalizeUploadAsync(new FinalizeUploadRequest(
            accountId,
            companyId,
            actor.Id,
            "receipt.pdf",
            "application/pdf",
            1024 * 1024,
            intent.ObjectKey,
            "Fuel receipt"));

        Assert.NotNull(result);
        Assert.Equal(1, result!.UploadPoints);
        Assert.Equal("Fuel receipt", result.Notes);
        Assert.Equal("BackblazeB2", result.StorageProvider);
        Assert.Equal("test-bucket", result.BucketName);
        Assert.Equal("version-1", result.StorageVersionId);

        var image = await context.Images.SingleAsync();
        Assert.Equal(accountId, image.AccountId);
        Assert.Equal(companyId, image.CompanyId);
        Assert.Equal("version-1", image.StorageVersionId);
        Assert.Equal(image.ImageId, (await context.UploadIntents.SingleAsync()).CompletedImageId);
        Assert.Equal(image.ImageId, (await context.ImageAccessRules.SingleAsync()).ImageId);

        var monthly = await context.UploadPointsMonthlies.SingleAsync(x => x.AccountId == accountId);
        Assert.Equal(1, monthly.PointsTotal);
    }

    [Fact]
    public async Task FinalizeUploadAsync_IsIdempotent_ForSameObjectKey()
    {
        await using var context = CreateContext();
        var accountId = await CreateAccountAsync(context, "upload-idempotent");
        var companyId = await CreateCompanyAsync(context, accountId, "Idempotent Company");
        var actor = await CreateUserAsync(context, accountId, "upload-idempotent", RoleType.Accountant);
        await AddCompanyScopeAsync(context, accountId, actor.Id, companyId, canWrite: true);

        var storage = new FakeFileStorageService();
        var service = new UploadsService(context, storage);
        var intent = await service.CreateUploadIntentAsync(new CreateUploadIntentRequest(
            accountId, companyId, actor.Id, "receipt.png", "image/png", 2 * 1024 * 1024, "Lunch"));
        storage.Store(intent, 2 * 1024 * 1024, "image/png");
        var request = new FinalizeUploadRequest(
            accountId,
            companyId,
            actor.Id,
            "receipt.png",
            "image/png",
            2 * 1024 * 1024,
            intent.ObjectKey,
            "Lunch");

        var first = await service.FinalizeUploadAsync(request);
        var second = await service.FinalizeUploadAsync(request);

        Assert.NotNull(first);
        Assert.NotNull(second);
        Assert.Equal(first!.ImageId, second!.ImageId);
        Assert.Equal(1, await context.Images.CountAsync());

        var monthly = await context.UploadPointsMonthlies.SingleAsync(x => x.AccountId == accountId);
        Assert.Equal(2, monthly.PointsTotal);
    }

    [Fact]
    public async Task FinalizeUploadAsync_RejectsClientOutsideAssignedCompany()
    {
        await using var context = CreateContext();
        var accountId = await CreateAccountAsync(context, "upload-client");
        var companyId = await CreateCompanyAsync(context, accountId, "Assigned Company");
        var client = await CreateUserAsync(context, accountId, "upload-client", RoleType.Client);

        var service = new UploadsService(context, new FakeFileStorageService());

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.FinalizeUploadAsync(new FinalizeUploadRequest(
            accountId,
            companyId,
            client.Id,
            "receipt.jpg",
            "image/jpeg",
            512 * 1024,
            "accounts/1/receipt.jpg",
            null)));
    }

    [Fact]
    public async Task FinalizeUploadAsync_AllowsAssignedClient()
    {
        await using var context = CreateContext();
        var accountId = await CreateAccountAsync(context, "upload-client-ok");
        var companyId = await CreateCompanyAsync(context, accountId, "Assigned Company");
        var client = await CreateUserAsync(context, accountId, "upload-client-ok", RoleType.Client);
        context.ClientCompanyMemberships.Add(new ClientCompanyMembership
        {
            AccountId = accountId,
            CompanyId = companyId,
            ClientUserId = client.Id,
            CreatedUtc = DateTimeOffset.UtcNow
        });
        await context.SaveChangesAsync();

        var storage = new FakeFileStorageService();
        var service = new UploadsService(context, storage);
        var intent = await service.CreateUploadIntentAsync(new CreateUploadIntentRequest(
            accountId, companyId, client.Id, "receipt.jpg", "image/jpeg", 512 * 1024, null));
        storage.Store(intent, 512 * 1024, "image/jpeg");
        var result = await service.FinalizeUploadAsync(new FinalizeUploadRequest(
            accountId,
            companyId,
            client.Id,
            "receipt.jpg",
            "image/jpeg",
            512 * 1024,
            intent.ObjectKey,
            null));

        Assert.NotNull(result);
        Assert.Equal(1, result!.UploadPoints);
        Assert.True(await context.Images.AnyAsync(x => x.UploadedByUserId == client.Id));
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("size")]
    [InlineData("type")]
    [InlineData("version")]
    [InlineData("expired")]
    public async Task FinalizeUploadAsync_RejectsUnverifiedObjects(string failure)
    {
        await using var context = CreateContext();
        var accountId = await CreateAccountAsync(context, "verification");
        var companyId = await CreateCompanyAsync(context, accountId, "Verification Company");
        var actor = await CreateUserAsync(context, accountId, "verification", RoleType.Accountant);
        await AddCompanyScopeAsync(context, accountId, actor.Id, companyId, canWrite: true);
        var storage = new FakeFileStorageService();
        var service = new UploadsService(context, storage);
        var intent = await service.CreateUploadIntentAsync(new CreateUploadIntentRequest(
            accountId, companyId, actor.Id, "receipt.pdf", "application/pdf", 1024, null));
        if (failure != "missing")
        {
            storage.Store(intent, failure == "size" ? 1025 : 1024,
                failure == "type" ? "image/png" : "application/pdf", failure == "version" ? "null" : "v1");
        }
        if (failure == "expired")
        {
            (await context.UploadIntents.SingleAsync()).ExpiresUtc = DateTimeOffset.UtcNow.AddMinutes(-1);
            await context.SaveChangesAsync();
        }

        var request = new FinalizeUploadRequest(accountId, companyId, actor.Id,
            "receipt.pdf", "application/pdf", 1024, intent.ObjectKey, null);
        await Assert.ThrowsAsync<InvalidOperationException>(() => service.FinalizeUploadAsync(request));
        Assert.Empty(await context.Images.ToListAsync());
        Assert.Empty(await context.UploadPointsMonthlies.ToListAsync());
    }

    [Fact]
    public async Task FinalizeUploadAsync_RejectsAnotherAuthorizedUser()
    {
        await using var context = CreateContext();
        var accountId = await CreateAccountAsync(context, "intent-owner");
        var companyId = await CreateCompanyAsync(context, accountId, "Shared Company");
        var owner = await CreateUserAsync(context, accountId, "intent-owner", RoleType.Accountant);
        var other = await CreateUserAsync(context, accountId, "intent-other", RoleType.Accountant);
        await AddCompanyScopeAsync(context, accountId, owner.Id, companyId, canWrite: true);
        await AddCompanyScopeAsync(context, accountId, other.Id, companyId, canWrite: true);
        var storage = new FakeFileStorageService();
        var service = new UploadsService(context, storage);
        var intent = await service.CreateUploadIntentAsync(new CreateUploadIntentRequest(
            accountId, companyId, owner.Id, "receipt.pdf", "application/pdf", 1024, null));
        storage.Store(intent, 1024, "application/pdf");

        var request = new FinalizeUploadRequest(accountId, companyId, other.Id,
            "receipt.pdf", "application/pdf", 1024, intent.ObjectKey, null);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.FinalizeUploadAsync(request));
        Assert.Empty(await context.Images.ToListAsync());
    }

    [Fact]
    public async Task FinalizeUploadAsync_RejectsChangedIntentDetails()
    {
        await using var context = CreateContext();
        var accountId = await CreateAccountAsync(context, "intent-details");
        var companyId = await CreateCompanyAsync(context, accountId, "Details Company");
        var actor = await CreateUserAsync(context, accountId, "intent-details", RoleType.Accountant);
        await AddCompanyScopeAsync(context, accountId, actor.Id, companyId, canWrite: true);
        var storage = new FakeFileStorageService();
        var service = new UploadsService(context, storage);
        var intent = await service.CreateUploadIntentAsync(new CreateUploadIntentRequest(
            accountId, companyId, actor.Id, "receipt.pdf", "application/pdf", 1024, "original"));
        storage.Store(intent, 1024, "application/pdf");

        var request = new FinalizeUploadRequest(accountId, companyId, actor.Id,
            "receipt.pdf", "application/pdf", 1024, intent.ObjectKey, "changed");
        await Assert.ThrowsAsync<ArgumentException>(() => service.FinalizeUploadAsync(request));
        Assert.Empty(await context.Images.ToListAsync());
    }

    [Theory]
    [InlineData(RoleType.Accountant)]
    [InlineData(RoleType.Client)]
    public async Task ListRecentUploadsAsync_WithoutCompanyOnlyReturnsAuthorizedCompanies(RoleType role)
    {
        await using var context = CreateContext();
        var accountId = await CreateAccountAsync(context, "list-scope");
        var allowed = await CreateCompanyAsync(context, accountId, "Allowed");
        var denied = await CreateCompanyAsync(context, accountId, "Denied");
        var actor = await CreateUserAsync(context, accountId, "list-scope", role);
        if (role == RoleType.Client)
        {
            context.ClientCompanyMemberships.Add(new ClientCompanyMembership
            {
                AccountId = accountId, CompanyId = allowed, ClientUserId = actor.Id, CreatedUtc = DateTimeOffset.UtcNow
            });
        }
        else
        {
            await AddCompanyScopeAsync(context, accountId, actor.Id, allowed, canWrite: false);
        }

        context.Images.AddRange(
            new Image { AccountId = accountId, CompanyId = allowed, FileName = "allowed.pdf", FileSizeBytes = 1 },
            new Image { AccountId = accountId, CompanyId = denied, FileName = "denied.pdf", FileSizeBytes = 1 });
        await context.SaveChangesAsync();
        var service = new UploadsService(context, new FakeFileStorageService());

        var items = await service.ListRecentUploadsAsync(accountId, null, actor.Id);
        Assert.Equal("allowed.pdf", Assert.Single(items).FileName);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.ListRecentUploadsAsync(accountId, denied, actor.Id));
    }

    private static async Task<long> CreateAccountAsync(AppDbContext context, string suffix)
    {
        var now = DateTimeOffset.UtcNow;
        var account = new Account
        {
            Name = $"Account-{suffix}",
            FirmName = $"Firm-{suffix}",
            SubscriptionStatus = "Active",
            CreatedUtc = now,
            UpdatedUtc = now
        };
        context.Accounts.Add(account);
        await context.SaveChangesAsync();
        return account.AccountId;
    }

    private static async Task<long> CreateCompanyAsync(AppDbContext context, long accountId, string name)
    {
        var now = DateTimeOffset.UtcNow;
        var company = new Company
        {
            AccountId = accountId,
            Name = name,
            Notes = null,
            IsActive = true,
            CreatedUtc = now,
            UpdatedUtc = now
        };
        context.Companies.Add(company);
        await context.SaveChangesAsync();
        return company.CompanyId;
    }

    private static async Task<ApplicationUser> CreateUserAsync(AppDbContext context, long accountId, string suffix, RoleType role)
    {
        var now = DateTimeOffset.UtcNow;
        var user = new ApplicationUser
        {
            AccountId = accountId,
            RoleType = role,
            DisplayName = $"User {suffix}",
            Email = $"{suffix}@receiptfish.local",
            UserName = $"{suffix}@receiptfish.local",
            IsActive = true,
            CreatedUtc = now,
            UpdatedUtc = now
        };
        context.Users.Add(user);
        await context.SaveChangesAsync();
        return user;
    }

    private static async Task AddCompanyScopeAsync(AppDbContext context, long accountId, string userId, long companyId, bool canWrite)
    {
        context.UserPermissionScopes.Add(new UserPermissionScope
        {
            AccountId = accountId,
            UserId = userId,
            ScopeType = PermissionScopeType.Company,
            ScopeCompanyId = companyId,
            ScopeClientUserId = null,
            IsAdministrator = false,
            CanRead = true,
            CanWrite = canWrite,
            CanDelete = false,
            CreatedUtc = DateTimeOffset.UtcNow
        });
        await context.SaveChangesAsync();
    }

    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"uploads-service-{Guid.NewGuid():N}")
            .Options;

        return new AppDbContext(options);
    }

    private sealed class FakeFileStorageService : IVerifiedFileStorageService
    {
        private readonly Dictionary<string, StoredObjectInfo> objects = new();

        public Task<CreateUploadUrlResult> CreateUploadUrlAsync(
            long accountId,
            long companyId,
            string fileName,
            string contentType,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new CreateUploadUrlResult(
                "BackblazeB2",
                "test-bucket",
                $"accounts/{accountId}/companies/{companyId}/{Guid.NewGuid():N}",
                "https://upload.local/test",
                DateTimeOffset.UtcNow.AddMinutes(15)));
        }

        public void Store(UploadIntentResponse intent, long size, string contentType, string version = "version-1")
        {
            objects[intent.ObjectKey] = new StoredObjectInfo(
                intent.StorageProvider, intent.BucketName, intent.ObjectKey, version, size, contentType);
        }

        public Task<StoredObjectInfo?> GetStoredObjectAsync(string objectKey, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(objects.GetValueOrDefault(objectKey));
        }
    }
}
