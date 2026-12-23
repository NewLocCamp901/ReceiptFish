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
    public async Task EditedImage_RejectsMoreThanTenMegabytes()
    {
        await using var context = CreateContext();
        var service = new SearchEditService(context, new FakeFileStorageService());
        const int size = 10 * 1024 * 1024 + 1;

        await Assert.ThrowsAsync<ArgumentException>(() => service.CreateEditedImageIntentAsync(
            new CreateEditedImageIntentRequest(1, 1, "actor", "edited.png", "image/png", size)));
        await Assert.ThrowsAsync<ArgumentException>(() => service.FinalizeEditedImageAsync(
            new FinalizeEditedImageRequest(1, 1, "actor", "edited.png", "image/png", size, "object", "")));
    }

    [Fact]
    public async Task SearchImagesAsync_FiltersToClientCompanyMembership()
    {
        await using var context = CreateContext();
        var accountId = await CreateAccountAsync(context, "search-client");
        var companyA = await CreateCompanyAsync(context, accountId, "A");
        var companyB = await CreateCompanyAsync(context, accountId, "B");
        var client = await CreateUserAsync(context, accountId, "search-client", RoleType.Client);

        context.ClientCompanyMemberships.Add(new ClientCompanyMembership
        {
            AccountId = accountId,
            CompanyId = companyA,
            ClientUserId = client.Id,
            CreatedUtc = DateTimeOffset.UtcNow
        });

        await CreateImageAsync(context, accountId, companyA, client.Id, "a.pdf", "in-a");
        await CreateImageAsync(context, accountId, companyB, client.Id, "b.pdf", "in-b");

        var service = new SearchEditService(context, new FakeFileStorageService());

        var results = await service.SearchImagesAsync(new SearchImagesRequest(accountId, client.Id, null, null));

        Assert.Single(results);
        Assert.Equal(companyA, results[0].CompanyId);
    }

    [Fact]
    public async Task UpdateImageMetadataAsync_Throws_WhenActorCannotWrite()
    {
        await using var context = CreateContext();
        var accountId = await CreateAccountAsync(context, "search-write");
        var companyId = await CreateCompanyAsync(context, accountId, "Write Company");
        var accountant = await CreateUserAsync(context, accountId, "search-write", RoleType.Accountant);
        await AddCompanyScopeAsync(context, accountId, accountant.Id, companyId, canRead: true, canWrite: false);
        var imageId = await CreateImageAsync(context, accountId, companyId, accountant.Id, "write.pdf", "old-text");

        var service = new SearchEditService(context, new FakeFileStorageService());

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.UpdateImageMetadataAsync(
            new UpdateImageMetadataRequest(accountId, imageId, accountant.Id, "new", "{}")));
    }

    [Fact]
    public async Task FinalizeEditedImageAsync_CreatesRevisionAndEditedImage()
    {
        await using var context = CreateContext();
        var accountId = await CreateAccountAsync(context, "search-edit");
        var companyId = await CreateCompanyAsync(context, accountId, "Edit Company");
        var accountant = await CreateUserAsync(context, accountId, "search-edit", RoleType.Accountant);
        await AddCompanyScopeAsync(context, accountId, accountant.Id, companyId, canRead: true, canWrite: true);
        var sourceImageId = await CreateImageAsync(context, accountId, companyId, accountant.Id, "original.png", "source");

        var service = new SearchEditService(context, new FakeFileStorageService());

        var intent = await service.CreateEditedImageIntentAsync(new CreateEditedImageIntentRequest(
            accountId,
            sourceImageId,
            accountant.Id,
            "edited.png",
            "image/png",
            10 * 1024 * 1024));
        Assert.Equal(10 * 1024 * 1024, intent.MaxFileSizeBytes);

        var edited = await service.FinalizeEditedImageAsync(new FinalizeEditedImageRequest(
            accountId,
            sourceImageId,
            accountant.Id,
            "edited.png",
            "image/png",
            10 * 1024 * 1024,
            intent.ObjectKey,
            "contrast adjusted"));

        Assert.NotNull(edited);
        Assert.Equal(10 * 1024 * 1024, edited.FileSizeBytes);
        Assert.Equal("Edited", edited!.SourceType);

        var revision = await context.ImageRevisions.SingleAsync();
        Assert.Equal(sourceImageId, revision.ImageId);
        Assert.Equal("contrast adjusted", revision.RevisionNotes);

        Assert.Equal(2, await context.Images.CountAsync());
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

    private static async Task<long> CreateImageAsync(AppDbContext context, long accountId, long companyId, string uploadedByUserId, string fileName, string inputText)
    {
        var now = DateTimeOffset.UtcNow;
        var image = new Image
        {
            AccountId = accountId,
            CompanyId = companyId,
            UploadedByUserId = uploadedByUserId,
            SourceType = ImageSourceType.WebUpload,
            FileName = fileName,
            ContentType = "application/pdf",
            FileSizeBytes = 100_000,
            StorageProvider = "Local",
            ObjectKey = $"accounts/{accountId}/{Guid.NewGuid():N}-{fileName}",
            BucketName = "receipt-fish-local",
            InputText = inputText,
            MetadataJson = "{}",
            UploadedUtc = now,
            CreatedUtc = now,
            UpdatedUtc = now
        };

        context.Images.Add(image);
        await context.SaveChangesAsync();
        return image.ImageId;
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

    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"search-edit-service-{Guid.NewGuid():N}")
            .Options;

        return new AppDbContext(options);
    }

    private sealed class FakeFileStorageService : IFileStorageService
    {
        public Task<CreateUploadUrlResult> CreateUploadUrlAsync(long accountId, long companyId, string fileName, string contentType, CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new CreateUploadUrlResult(
                "Local",
                "receipt-fish-local",
                $"accounts/{accountId}/companies/{companyId}/edited/{Guid.NewGuid():N}-{fileName}",
                "https://upload.local/edited",
                DateTimeOffset.UtcNow.AddMinutes(15)));
        }
    }
}
