using Microsoft.EntityFrameworkCore;
using ReceiptFish.Web.Application.Companies;
using ReceiptFish.Web.Infrastructure.Identity;
using ReceiptFish.Web.Infrastructure.Persistence;
using ReceiptFish.Web.Infrastructure.Persistence.Entities;
using ReceiptFish.Web.Infrastructure.Persistence.Enums;
using Xunit;

namespace ReceiptFish.Tests;

public sealed class CompaniesServiceTests
{
    [Fact]
    public async Task CreateCompanyAsync_PersistsCompany_WhenActorIsAdmin()
    {
        await using var context = CreateContext();
        var accountId = await CreateAccountAsync(context, "acct-create");
        var actor = await CreateAccountantAsync(context, accountId, "admin-create");
        var existingCompanyId = await CreateCompanyAsync(context, accountId, "Anchor");
        await AddCompanyScopeAsync(context, accountId, actor.Id, existingCompanyId, isAdministrator: true, canRead: true, canWrite: true);

        var service = new CompaniesService(context);

        var companyId = await service.CreateCompanyAsync(new CreateCompanyRequest(
            accountId,
            actor.Id,
            "Contoso",
            "Primary client group",
            true));

        var persisted = await context.Companies.SingleAsync(x => x.CompanyId == companyId);

        Assert.Equal(accountId, persisted.AccountId);
        Assert.Equal("Contoso", persisted.Name);
        Assert.Equal("Primary client group", persisted.Notes);
        Assert.True(persisted.IsActive);
    }

    [Fact]
    public async Task CreateCompanyAsync_Throws_WhenActorNotAdmin()
    {
        await using var context = CreateContext();
        var accountId = await CreateAccountAsync(context, "acct-create-forbidden");
        var actor = await CreateAccountantAsync(context, accountId, "non-admin-create");
        var existingCompanyId = await CreateCompanyAsync(context, accountId, "Anchor");
        await AddCompanyScopeAsync(context, accountId, actor.Id, existingCompanyId, isAdministrator: false, canRead: true, canWrite: true);

        var service = new CompaniesService(context);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.CreateCompanyAsync(new CreateCompanyRequest(
            accountId,
            actor.Id,
            "Contoso",
            null,
            true)));
    }

    [Fact]
    public async Task GetCompaniesAsync_Throws_WhenAccountMissing()
    {
        await using var context = CreateContext();
        var service = new CompaniesService(context);

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.GetCompaniesAsync(999999, "actor"));
    }

    [Fact]
    public async Task GetCompaniesAsync_FiltersToReadableScopedCompanies_WhenActorNotAdmin()
    {
        await using var context = CreateContext();
        var accountId = await CreateAccountAsync(context, "acct-list");
        var actor = await CreateAccountantAsync(context, accountId, "reader-list");
        var zuluId = await CreateCompanyAsync(context, accountId, "Zulu");
        var alphaId = await CreateCompanyAsync(context, accountId, "Alpha");
        await AddCompanyScopeAsync(context, accountId, actor.Id, alphaId, isAdministrator: false, canRead: true, canWrite: false);

        var service = new CompaniesService(context);

        var companies = await service.GetCompaniesAsync(accountId, actor.Id);

        Assert.Single(companies);
        Assert.Equal("Alpha", companies[0].Name);
        Assert.DoesNotContain(companies, x => x.CompanyId == zuluId);
    }

    [Fact]
    public async Task UpdateCompanyAsync_UpdatesCompany_WhenActorHasWriteScope()
    {
        await using var context = CreateContext();
        var accountId = await CreateAccountAsync(context, "acct-update");
        var actor = await CreateAccountantAsync(context, accountId, "writer-update");
        var companyId = await CreateCompanyAsync(context, accountId, "Old Name", "Old");
        await AddCompanyScopeAsync(context, accountId, actor.Id, companyId, isAdministrator: false, canRead: true, canWrite: true);

        var service = new CompaniesService(context);

        var updated = await service.UpdateCompanyAsync(new UpdateCompanyRequest(
            companyId,
            accountId,
            actor.Id,
            "New Name",
            "New",
            false));

        var persisted = await context.Companies.SingleAsync(x => x.CompanyId == companyId);

        Assert.True(updated);
        Assert.Equal("New Name", persisted.Name);
        Assert.Equal("New", persisted.Notes);
        Assert.False(persisted.IsActive);
    }

    [Fact]
    public async Task UpdateCompanyAsync_Throws_WhenActorMissingWriteScope()
    {
        await using var context = CreateContext();
        var accountId = await CreateAccountAsync(context, "acct-no-write");
        var actor = await CreateAccountantAsync(context, accountId, "reader-only");
        var companyId = await CreateCompanyAsync(context, accountId, "Name");
        await AddCompanyScopeAsync(context, accountId, actor.Id, companyId, isAdministrator: false, canRead: true, canWrite: false);

        var service = new CompaniesService(context);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.UpdateCompanyAsync(new UpdateCompanyRequest(
            companyId,
            accountId,
            actor.Id,
            "Updated",
            null,
            true)));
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

    private static async Task<ApplicationUser> CreateAccountantAsync(AppDbContext context, long accountId, string suffix)
    {
        var now = DateTimeOffset.UtcNow;
        var user = new ApplicationUser
        {
            AccountId = accountId,
            RoleType = RoleType.Accountant,
            DisplayName = $"Accountant {suffix}",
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

    private static async Task<long> CreateCompanyAsync(AppDbContext context, long accountId, string name, string? notes = null)
    {
        var now = DateTimeOffset.UtcNow;
        var company = new Company
        {
            AccountId = accountId,
            Name = name,
            Notes = notes,
            IsActive = true,
            CreatedUtc = now,
            UpdatedUtc = now
        };

        context.Companies.Add(company);
        await context.SaveChangesAsync();
        return company.CompanyId;
    }

    private static async Task AddCompanyScopeAsync(AppDbContext context, long accountId, string userId, long companyId, bool isAdministrator, bool canRead, bool canWrite)
    {
        context.UserPermissionScopes.Add(new UserPermissionScope
        {
            AccountId = accountId,
            UserId = userId,
            ScopeType = PermissionScopeType.Company,
            ScopeCompanyId = companyId,
            ScopeClientUserId = null,
            IsAdministrator = isAdministrator,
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
            .UseInMemoryDatabase($"companies-service-{Guid.NewGuid():N}")
            .Options;

        return new AppDbContext(options);
    }
}
