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
    public async Task GetSummaryAsync_ReturnsOnlyReadableCompanyActivityAndPointsInDateRange()
    {
        await using var context = CreateContext();
        var account = await CreateAccountAsync(context);
        var companyA = await CreateCompanyAsync(context, account.AccountId, "Company A");
        var companyB = await CreateCompanyAsync(context, account.AccountId, "Company B");
        var accountant = await CreateUserAsync(context, account.AccountId, "Accountant", RoleType.Accountant);
        var client = await CreateUserAsync(context, account.AccountId, "Client", RoleType.Client);
        var startUtc = new DateTimeOffset(2026, 3, 1, 0, 0, 0, TimeSpan.Zero);
        var endUtc = new DateTimeOffset(2026, 3, 31, 23, 59, 59, TimeSpan.Zero);

        context.UserPermissionScopes.Add(new UserPermissionScope
        {
            AccountId = account.AccountId,
            UserId = accountant.Id,
            ScopeType = PermissionScopeType.Company,
            ScopeCompanyId = companyA.CompanyId,
            CanRead = true,
            CreatedUtc = startUtc
        });
        context.Images.AddRange(
            CreateImage(account.AccountId, companyA.CompanyId, client.Id, "in-range.pdf", startUtc.AddDays(5), 100),
            CreateImage(account.AccountId, companyA.CompanyId, client.Id, "out-of-range.pdf", endUtc.AddTicks(1), 200),
            CreateImage(account.AccountId, companyB.CompanyId, client.Id, "out-of-scope.pdf", startUtc.AddDays(5), 300));
        context.UploadPointsMonthlies.AddRange(
            new UploadPointsMonthly { AccountId = account.AccountId, YearMonth = "2026-03", PointsTotal = 7 },
            new UploadPointsMonthly { AccountId = account.AccountId, YearMonth = "2026-04", PointsTotal = 11 });
        await context.SaveChangesAsync();

        var service = new ReportsService(context);
        var report = await service.GetSummaryAsync(new ReportsRequest(account.AccountId, accountant.Id, startUtc, endUtc));

        Assert.Equal(1, report.TotalUploads);
        Assert.Equal(100, report.TotalBytes);
        var companyActivity = Assert.Single(report.Companies);
        Assert.Equal(companyA.CompanyId, companyActivity.CompanyId);
        Assert.Equal(1, companyActivity.UploadCount);
        var userActivity = Assert.Single(report.Users);
        Assert.Equal(client.Id, userActivity.UserId);
        Assert.Equal(7, Assert.Single(report.MonthlyUploadPoints).PointsTotal);
        Assert.Equal("2026-03", report.MonthlyUploadPoints[0].YearMonth);
    }

    [Fact]
    public async Task GetSummaryAsync_ClientSeesOnlyMemberCompaniesAndNoAccountUploadPoints()
    {
        await using var context = CreateContext();
        var account = await CreateAccountAsync(context);
        var memberCompany = await CreateCompanyAsync(context, account.AccountId, "Member Company");
        var otherCompany = await CreateCompanyAsync(context, account.AccountId, "Other Company");
        var client = await CreateUserAsync(context, account.AccountId, "Client Reader", RoleType.Client);
        var otherClient = await CreateUserAsync(context, account.AccountId, "Other Client", RoleType.Client);
        var startUtc = new DateTimeOffset(2026, 3, 1, 0, 0, 0, TimeSpan.Zero);
        var endUtc = new DateTimeOffset(2026, 3, 31, 23, 59, 59, TimeSpan.Zero);

        context.ClientCompanyMemberships.Add(new ClientCompanyMembership
        {
            AccountId = account.AccountId,
            ClientUserId = client.Id,
            CompanyId = memberCompany.CompanyId,
            CreatedUtc = startUtc
        });
        context.Images.AddRange(
            CreateImage(account.AccountId, memberCompany.CompanyId, client.Id, "mine.pdf", startUtc.AddDays(1), 100),
            CreateImage(account.AccountId, memberCompany.CompanyId, otherClient.Id, "permitted-company.pdf", startUtc.AddDays(2), 200),
            CreateImage(account.AccountId, otherCompany.CompanyId, otherClient.Id, "outside-company.pdf", startUtc.AddDays(3), 300));
        context.UploadPointsMonthlies.Add(new UploadPointsMonthly
        {
            AccountId = account.AccountId,
            YearMonth = "2026-03",
            PointsTotal = 99
        });
        await context.SaveChangesAsync();

        var service = new ReportsService(context);
        var report = await service.GetSummaryAsync(new ReportsRequest(account.AccountId, client.Id, startUtc, endUtc));

        Assert.Equal(2, report.TotalUploads);
        Assert.Equal(300, report.TotalBytes);
        Assert.Equal(2, report.Users.Sum(x => x.UploadCount));
        Assert.Empty(report.MonthlyUploadPoints);
    }

    [Fact]
    public async Task GetSummaryAsync_RejectsReversedDateRange()
    {
        await using var context = CreateContext();
        var service = new ReportsService(context);
        var startUtc = DateTimeOffset.UtcNow;

        await Assert.ThrowsAsync<ArgumentException>(() => service.GetSummaryAsync(
            new ReportsRequest(1, "actor", startUtc, startUtc.AddDays(-1))));
    }

    private static async Task<Account> CreateAccountAsync(AppDbContext context)
    {
        var now = DateTimeOffset.UtcNow;
        var account = new Account
        {
            Name = "Reports Account",
            FirmName = "Reports Firm",
            SubscriptionStatus = "Active",
            CreatedUtc = now,
            UpdatedUtc = now
        };
        context.Accounts.Add(account);
        await context.SaveChangesAsync();
        return account;
    }

    private static async Task<Company> CreateCompanyAsync(AppDbContext context, long accountId, string name)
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
        return company;
    }

    private static async Task<ApplicationUser> CreateUserAsync(AppDbContext context, long accountId, string displayName, RoleType roleType)
    {
        var now = DateTimeOffset.UtcNow;
        var user = new ApplicationUser
        {
            AccountId = accountId,
            RoleType = roleType,
            DisplayName = displayName,
            Email = $"{Guid.NewGuid():N}@receiptfish.local",
            UserName = $"{Guid.NewGuid():N}@receiptfish.local",
            IsActive = true,
            CreatedUtc = now,
            UpdatedUtc = now
        };
        context.Users.Add(user);
        await context.SaveChangesAsync();
        return user;
    }

    private static Image CreateImage(long accountId, long companyId, string uploaderId, string fileName, DateTimeOffset uploadedUtc, long size)
    {
        return new Image
        {
            AccountId = accountId,
            CompanyId = companyId,
            UploadedByUserId = uploaderId,
            SourceType = ImageSourceType.WebUpload,
            FileName = fileName,
            ContentType = "application/pdf",
            FileSizeBytes = size,
            StorageProvider = "Local",
            ObjectKey = $"reports/{Guid.NewGuid():N}.pdf",
            BucketName = "receipt-fish-local",
            InputText = string.Empty,
            MetadataJson = "{}",
            UploadedUtc = uploadedUtc,
            CreatedUtc = uploadedUtc,
            UpdatedUtc = uploadedUtc
        };
    }

    private static AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase($"reports-service-{Guid.NewGuid():N}")
            .Options;
        return new AppDbContext(options);
    }
}
