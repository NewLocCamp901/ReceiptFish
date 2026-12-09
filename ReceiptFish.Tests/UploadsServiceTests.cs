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
            5 * 1024 * 1024 + 1,
            null)));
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

        var service = new UploadsService(context, new FakeFileStorageService());
        var result = await service.FinalizeUploadAsync(new FinalizeUploadRequest(
            accountId,
            companyId,
            actor.Id,
            "receipt.pdf",
            "application/pdf",
            1024 * 1024,
            "accounts/1/receipt.pdf",
            "Fuel receipt"));

        Assert.NotNull(result);
        Assert.Equal(1, result!.UploadPoints);
        Assert.Equal("Fuel receipt", result.Notes);

        var image = await context.Images.SingleAsync();
        Assert.Equal(accountId, image.AccountId);
        Assert.Equal(companyId, image.CompanyId);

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

        var service = new UploadsService(context, new FakeFileStorageService());
        var request = new FinalizeUploadRequest(
            accountId,
            companyId,
            actor.Id,
            "receipt.png",
            "image/png",
            2 * 1024 * 1024,
            "accounts/1/idempotent.png",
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

        var service = new UploadsService(context, new FakeFileStorageService());
        var result = await service.FinalizeUploadAsync(new FinalizeUploadRequest(
            accountId,
            companyId,
            client.Id,
            "receipt.jpg",
            "image/jpeg",
            512 * 1024,
            "accounts/1/receipt.jpg",
            null));

        Assert.NotNull(result);
        Assert.Equal(1, result!.UploadPoints);
        Assert.True(await context.Images.AnyAsync(x => x.UploadedByUserId == client.Id));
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
                $"accounts/{accountId}/companies/{companyId}/{Guid.NewGuid():N}-{fileName}",
                "https://upload.local/test",
                DateTimeOffset.UtcNow.AddMinutes(15)));
        }
    }
}
