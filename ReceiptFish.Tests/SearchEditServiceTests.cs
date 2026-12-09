using Microsoft.EntityFrameworkCore;
using ReceiptFish.Web.Application.SearchEdit;
using ReceiptFish.Web.Application.Uploads;
using ReceiptFish.Web.Infrastructure.Identity;
using ReceiptFish.Web.Infrastructure.Persistence;
using ReceiptFish.Web.Infrastructure.Persistence.Entities;
using ReceiptFish.Web.Infrastructure.Persistence.Enums;
using Xunit;

namespace ReceiptFish.Tests;

public sealed class SearchEditServiceTests
{
    [Fact]
    public async Task SearchImagesAsync_ReturnsScopedResults_WithQueryFilter()
    {
        await using var context = CreateContext();
        var accountId = await CreateAccountAsync(context, "search-query");
        var companyA = await CreateCompanyAsync(context, accountId, "Company Alpha");
        var companyB = await CreateCompanyAsync(context, accountId, "Company Beta");
        var actor = await CreateUserAsync(context, accountId, "actor-search", RoleType.Accountant);
        var uploader = await CreateUserAsync(context, accountId, "uploader-search", RoleType.Client);

        await AddCompanyScopeAsync(context, accountId, actor.Id, companyA, canRead: true, canWrite: true);

        await AddImageAsync(context, accountId, companyA, uploader.Id, "alpha-receipt.pdf", "Fuel note", "accounts/a/alpha.pdf");
        await AddImageAsync(context, accountId, companyB, uploader.Id, "beta-receipt.pdf", "Hotel note", "accounts/a/beta.pdf");

        var service = new SearchEditService(context, new FakeFileStorageService());

        var results = await service.SearchImagesAsync(new SearchImagesRequest(
            accountId,
            actor.Id,
            null,
            "fuel",
            100));

        Assert.Single(results);
        Assert.Equal(companyA, results[0].CompanyId);
        Assert.Equal("alpha-receipt.pdf", results[0].FileName);
    }

    [Fact]
    public async Task UpdateImageMetadataAsync_RejectsClientEditingOtherUsersImage()
    {
        await using var context = CreateContext();
        var accountId = await CreateAccountAsync(context, "client-metadata");
        var companyId = await CreateCompanyAsync(context, accountId, "Scoped Company");
        var uploader = await CreateUserAsync(context, accountId, "uploader-client", RoleType.Client);
        var otherClient = await CreateUserAsync(context, accountId, "other-client", RoleType.Client);

        await AddClientMembershipAsync(context, accountId, companyId, uploader.Id);
        await AddClientMembershipAsync(context, accountId, companyId, otherClient.Id);

        var imageId = await AddImageAsync(context, accountId, companyId, uploader.Id, "receipt.jpg", "Original", "accounts/a/original.jpg");

        var service = new SearchEditService(context, new FakeFileStorageService());

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.UpdateImageMetadataAsync(new UpdateImageMetadataRequest(
            accountId,
            imageId,
            otherClient.Id,
            "Changed",
            "{}")));
    }

    [Fact]
    public async Task CreateEditedImageIntentAsync_RejectsOversizedFile()
    {
        await using var context = CreateContext();
        var accountId = await CreateAccountAsync(context, "intent-size");
        var companyId = await CreateCompanyAsync(context, accountId, "Intent Company");
        var actor = await CreateUserAsync(context, accountId, "intent-actor", RoleType.Accountant);
        await AddCompanyScopeAsync(context, accountId, actor.Id, companyId, canRead: true, canWrite: true);

        var imageId = await AddImageAsync(context, accountId, companyId, actor.Id, "receipt.pdf", "Original", "accounts/a/original.pdf");

        var service = new SearchEditService(context, new FakeFileStorageService());

        await Assert.ThrowsAsync<ArgumentException>(() => service.CreateEditedImageIntentAsync(new CreateEditedImageIntentRequest(
            accountId,
            imageId,
            actor.Id,
            "edited.pdf",
            "application/pdf",
            SearchEditService.MaxFileSizeBytes + 1,
            "Revision")));
    }

    [Fact]
    public async Task FinalizeEditedImageAsync_PersistsRevision_AndIsIdempotent()
    {
        await using var context = CreateContext();
        var accountId = await CreateAccountAsync(context, "finalize-revision");
        var companyId = await CreateCompanyAsync(context, accountId, "Revision Company");
        var actor = await CreateUserAsync(context, accountId, "revision-actor", RoleType.Accountant);
        await AddCompanyScopeAsync(context, accountId, actor.Id, companyId, canRead: true, canWrite: true);

        var imageId = await AddImageAsync(context, accountId, companyId, actor.Id, "receipt.png", "Original", "accounts/a/original.png");

        var service = new SearchEditService(context, new FakeFileStorageService());

        var intent = await service.CreateEditedImageIntentAsync(new CreateEditedImageIntentRequest(
            accountId,
            imageId,
            actor.Id,
            "edited.png",
            "image/png",
            1024,
            "first pass"));

        var first = await service.FinalizeEditedImageAsync(new FinalizeEditedImageRequest(
            accountId,
            imageId,
            actor.Id,
            "edited.png",
            "image/png",
            1024,
            intent.ObjectKey,
            "first pass"));

        var second = await service.FinalizeEditedImageAsync(new FinalizeEditedImageRequest(
            accountId,
            imageId,
            actor.Id,
            "edited.png",
            "image/png",
            1024,
            intent.ObjectKey,
            "second pass"));

        Assert.NotNull(first);
        Assert.NotNull(second);

        var image = await context.Images.SingleAsync(x => x.ImageId == imageId);
        Assert.Equal(ImageSourceType.Edited, image.SourceType);
        Assert.Equal(intent.ObjectKey, image.ObjectKey);

        var revisions = await context.ImageRevisions.Where(x => x.ImageId == imageId).ToListAsync();
        Assert.Single(revisions);
        Assert.Equal("accounts/a/original.png", revisions[0].PreviousObjectKey);
        Assert.Equal(intent.ObjectKey, revisions[0].NewObjectKey);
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
            IsActive = true,
            CreatedUtc = now,
            UpdatedUtc = now
        };

        context.Companies.Add(company);
        await context.SaveChangesAsync();
        return company.CompanyId;
    }

    private static async Task<ApplicationUser> CreateUserAsync(AppDbContext context, long accountId, string suffix, RoleType roleType)
    {
        var now = DateTimeOffset.UtcNow;
        var user = new ApplicationUser
        {
            AccountId = accountId,
            RoleType = roleType,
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

    private static async Task AddCompanyScopeAsync(AppDbContext context, long accountId, string userId, long companyId, bool canRead, bool canWrite)
    {
        context.UserPermissionScopes.Add(new UserPermissionScope
        {
            AccountId = accountId,
            UserId = userId,
            ScopeType = PermissionScopeType.Company,
            ScopeCompanyId = companyId,
            ScopeClientUserId = null,
            IsAdministrator = false,
            CanRead = canRead,
            CanWrite = canWrite,
            CanDelete = false,
            CreatedUtc = DateTimeOffset.UtcNow
        });

        await context.SaveChangesAsync();
    }

    private static async Task AddClientMembershipAsync(AppDbContext context, long accountId, long companyId, string clientUserId)
    {
        context.ClientCompanyMemberships.Add(new ClientCompanyMembership
        {
            AccountId = accountId,
            CompanyId = companyId,
            ClientUserId = clientUserId,
            CreatedUtc = DateTimeOffset.UtcNow
        });

        await context.SaveChangesAsync();
    }

    private static async Task<long> AddImageAsync(AppDbContext context, long accountId, long companyId, string uploaderId, string fileName, string notes, string objectKey)
    {
        var now = DateTimeOffset.UtcNow;
        var image = new Image
        {
            AccountId = accountId,
            CompanyId = companyId,
            UploadedByUserId = uploaderId,
            SourceType = ImageSourceType.WebUpload,
            FileName = fileName,
            ContentType = "image/png",
            FileSizeBytes = 1024,
            StorageProvider = "Local",
            ObjectKey = objectKey,
            BucketName = "receipt-fish-local",
            InputText = notes,
            MetadataJson = "{}",
            UploadedUtc = now,
            CreatedUtc = now,
            UpdatedUtc = now
        };

        context.Images.Add(image);
        await context.SaveChangesAsync();
        return image.ImageId;
    }

    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"search-edit-service-{Guid.NewGuid():N}")
            .Options;

        return new AppDbContext(options);
    }

    private sealed class FakeFileStorageService : IFileStorageService
    {
        public Task<CreateUploadUrlResult> CreateUploadUrlAsync(
            long accountId,
            long companyId,
            string fileName,
            string contentType,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new CreateUploadUrlResult(
                "Local",
                "receipt-fish-local",
                $"accounts/{accountId}/companies/{companyId}/edited-{Guid.NewGuid():N}-{fileName}",
                "https://upload.local/test",
                DateTimeOffset.UtcNow.AddMinutes(15)));
        }
    }
}
