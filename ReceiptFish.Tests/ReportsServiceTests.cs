using Microsoft.EntityFrameworkCore;
using ReceiptFish.Web.Application.Reports;
using ReceiptFish.Web.Infrastructure.Identity;
using ReceiptFish.Web.Infrastructure.Persistence;
using ReceiptFish.Web.Infrastructure.Persistence.Entities;
using ReceiptFish.Web.Infrastructure.Persistence.Enums;
using Xunit;

namespace ReceiptFish.Tests;

public sealed class ReportsServiceTests
{
    [Fact]
    public async Task GetSummaryAsync_FiltersToClientMembershipCompanies()
    {
        await using var context = CreateContext();
        var accountId = await CreateAccountAsync(context, "reports-client");
        var companyA = await CreateCompanyAsync(context, accountId, "Company A");
        var companyB = await CreateCompanyAsync(context, accountId, "Company B");
        var client = await CreateUserAsync(context, accountId, "reports-client", RoleType.Client);

        context.ClientCompanyMemberships.Add(new ClientCompanyMembership
        {
            AccountId = accountId,
            CompanyId = companyA,
            ClientUserId = client.Id,
            CreatedUtc = DateTimeOffset.UtcNow
        });

        await CreateImageAsync(context, accountId, companyA, client.Id, 100_000, DateTimeOffset.UtcNow.AddDays(-2));
        await CreateImageAsync(context, accountId, companyB, client.Id, 200_000, DateTimeOffset.UtcNow.AddDays(-1));

        var service = new ReportsService(context);

        var result = await service.GetSummaryAsync(new ReportsSummaryRequest(
            accountId,
            client.Id,
            DateTimeOffset.UtcNow.AddDays(-10),
            DateTimeOffset.UtcNow,
            null));

        Assert.Single(result.CompanyActivity);
        Assert.Equal(companyA, result.CompanyActivity[0].CompanyId);
    }

    [Fact]
    public async Task GetSummaryAsync_Throws_WhenCompanyFilterNotReadable()
    {
        await using var context = CreateContext();
        var accountId = await CreateAccountAsync(context, "reports-forbidden");
        var companyA = await CreateCompanyAsync(context, accountId, "Readable");
        var companyB = await CreateCompanyAsync(context, accountId, "NotReadable");
        var accountant = await CreateUserAsync(context, accountId, "reports-forbidden", RoleType.Accountant);
        await AddCompanyScopeAsync(context, accountId, accountant.Id, companyA, canRead: true);

        var service = new ReportsService(context);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.GetSummaryAsync(new ReportsSummaryRequest(
            accountId,
            accountant.Id,
            DateTimeOffset.UtcNow.AddDays(-10),
            DateTimeOffset.UtcNow,
            companyB)));
    }

    [Fact]
    public async Task GetSummaryAsync_ReturnsMonthlyPointsWithinRange()
    {
        await using var context = CreateContext();
        var accountId = await CreateAccountAsync(context, "reports-points");
        var company = await CreateCompanyAsync(context, accountId, "Company");
        var accountant = await CreateUserAsync(context, accountId, "reports-points", RoleType.Accountant);
        await AddCompanyScopeAsync(context, accountId, accountant.Id, company, canRead: true);

        context.UploadPointsMonthlies.AddRange(
            new UploadPointsMonthly
            {
                AccountId = accountId,
                YearMonth = "2026-10",
                PointsTotal = 5,
                CreatedUtc = DateTimeOffset.UtcNow,
                UpdatedUtc = DateTimeOffset.UtcNow
            },
            new UploadPointsMonthly
            {
                AccountId = accountId,
                YearMonth = "2026-11",
                PointsTotal = 8,
                CreatedUtc = DateTimeOffset.UtcNow,
                UpdatedUtc = DateTimeOffset.UtcNow
            },
            new UploadPointsMonthly
            {
                AccountId = accountId,
                YearMonth = "2026-12",
                PointsTotal = 13,
                CreatedUtc = DateTimeOffset.UtcNow,
                UpdatedUtc = DateTimeOffset.UtcNow
            });
        await context.SaveChangesAsync();

        var service = new ReportsService(context);

        var result = await service.GetSummaryAsync(new ReportsSummaryRequest(
            accountId,
            accountant.Id,
            new DateTimeOffset(2026, 11, 1, 0, 0, 0, TimeSpan.Zero),
            new DateTimeOffset(2026, 12, 31, 23, 59, 59, TimeSpan.Zero),
            null));

        Assert.Equal(2, result.MonthlyUploadPoints.Count);
        Assert.Equal(21, result.TotalUploadPoints);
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

    private static async Task AddCompanyScopeAsync(AppDbContext context, long accountId, string userId, long companyId, bool canRead)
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
            CanWrite = false,
            CanDelete = false,
            CreatedUtc = DateTimeOffset.UtcNow
        });

        await context.SaveChangesAsync();
    }

    private static async Task<long> CreateImageAsync(AppDbContext context, long accountId, long companyId, string uploadedByUserId, long bytes, DateTimeOffset uploadedUtc)
    {
        var image = new Image
        {
            AccountId = accountId,
            CompanyId = companyId,
            UploadedByUserId = uploadedByUserId,
            SourceType = ImageSourceType.WebUpload,
            FileName = $"file-{Guid.NewGuid():N}.pdf",
            ContentType = "application/pdf",
            FileSizeBytes = bytes,
            StorageProvider = "Local",
            ObjectKey = $"accounts/{accountId}/{Guid.NewGuid():N}.pdf",
            BucketName = "receipt-fish-local",
            InputText = string.Empty,
            MetadataJson = "{}",
            UploadedUtc = uploadedUtc,
            CreatedUtc = uploadedUtc,
            UpdatedUtc = uploadedUtc
        };

        context.Images.Add(image);
        await context.SaveChangesAsync();
        return image.ImageId;
    }

    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"reports-service-{Guid.NewGuid():N}")
            .Options;

        return new AppDbContext(options);
    }
}
