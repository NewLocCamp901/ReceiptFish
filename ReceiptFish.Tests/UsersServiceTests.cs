using Microsoft.EntityFrameworkCore;
using ReceiptFish.Web.Application.Users;
using ReceiptFish.Web.Infrastructure.Identity;
using ReceiptFish.Web.Infrastructure.Persistence;
using ReceiptFish.Web.Infrastructure.Persistence.Entities;
using ReceiptFish.Web.Infrastructure.Persistence.Enums;
using Xunit;

namespace ReceiptFish.Tests;

public sealed class UsersServiceTests
{
    [Fact]
    public async Task CreateClientUserAsync_PersistsClientUserAndMembership_WhenActorHasWriteScope()
    {
        await using var context = CreateContext();
        var accountId = await CreateAccountAsync(context, "users-create");
        var companyId = await CreateCompanyAsync(context, accountId, "Company A");
        var actor = await CreateAccountantAsync(context, accountId, "users-create-actor");
        await AddCompanyScopeAsync(context, accountId, actor.Id, companyId, canRead: true, canWrite: true, isAdministrator: true);

        var service = new UsersService(context);

        var userId = await service.CreateClientUserAsync(new CreateClientUserRequest(
            accountId,
            companyId,
            actor.Id,
            "client@receiptfish.local",
            "Client One",
            "555-0101",
            true));

        var user = await context.Users.SingleAsync(x => x.Id == userId);
        var membership = await context.ClientCompanyMemberships.SingleAsync(x => x.ClientUserId == userId);

        Assert.Equal(accountId, user.AccountId);
        Assert.Equal(RoleType.Client, user.RoleType);
        Assert.Equal("Client One", user.DisplayName);
        Assert.Equal(companyId, membership.CompanyId);
    }

    [Fact]
    public async Task CreateClientUserAsync_Throws_WhenActorHasNoWriteScope()
    {
        await using var context = CreateContext();
        var accountId = await CreateAccountAsync(context, "users-create-forbidden");
        var companyId = await CreateCompanyAsync(context, accountId, "Company A");
        var actor = await CreateAccountantAsync(context, accountId, "users-no-write-actor");
        await AddCompanyScopeAsync(context, accountId, actor.Id, companyId, canRead: true, canWrite: false, isAdministrator: false);

        var service = new UsersService(context);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.CreateClientUserAsync(new CreateClientUserRequest(
            accountId,
            companyId,
            actor.Id,
            "client@receiptfish.local",
            "Client One",
            "555-0101",
            true)));
    }

    [Fact]
    public async Task GetClientUsersAsync_ReturnsCompanyScopedClients_WhenActorHasReadScope()
    {
        await using var context = CreateContext();
        var accountId = await CreateAccountAsync(context, "users-list");
        var companyA = await CreateCompanyAsync(context, accountId, "Company A");
        var companyB = await CreateCompanyAsync(context, accountId, "Company B");
        var actor = await CreateAccountantAsync(context, accountId, "users-read-actor");
        await AddCompanyScopeAsync(context, accountId, actor.Id, companyA, canRead: true, canWrite: true, isAdministrator: true);
        await AddCompanyScopeAsync(context, accountId, actor.Id, companyB, canRead: false, canWrite: false, isAdministrator: false);

        var service = new UsersService(context);

        await service.CreateClientUserAsync(new CreateClientUserRequest(accountId, companyA, actor.Id, "a@receiptfish.local", "Alpha", null, true));
        await AddCompanyScopeAsync(context, accountId, actor.Id, companyB, canRead: true, canWrite: true, isAdministrator: true);
        await service.CreateClientUserAsync(new CreateClientUserRequest(accountId, companyB, actor.Id, "b@receiptfish.local", "Beta", null, true));

        var users = await service.GetClientUsersAsync(accountId, companyA, actor.Id);

        Assert.Single(users);
        Assert.Equal("Alpha", users[0].DisplayName);
    }

    [Fact]
    public async Task GetClientUsersAsync_Throws_WhenActorMissingReadScope()
    {
        await using var context = CreateContext();
        var accountId = await CreateAccountAsync(context, "users-read-forbidden");
        var companyId = await CreateCompanyAsync(context, accountId, "Company A");
        var actor = await CreateAccountantAsync(context, accountId, "users-read-forbidden-actor");
        await AddCompanyScopeAsync(context, accountId, actor.Id, companyId, canRead: false, canWrite: true, isAdministrator: false);

        var service = new UsersService(context);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.GetClientUsersAsync(accountId, companyId, actor.Id));
    }

    [Fact]
    public async Task UpdateClientUserAsync_UpdatesUserAndMovesMembership_WhenActorHasWriteScope()
    {
        await using var context = CreateContext();
        var accountId = await CreateAccountAsync(context, "users-update");
        var companyA = await CreateCompanyAsync(context, accountId, "Company A");
        var companyB = await CreateCompanyAsync(context, accountId, "Company B");
        var actor = await CreateAccountantAsync(context, accountId, "users-update-actor");
        await AddCompanyScopeAsync(context, accountId, actor.Id, companyA, canRead: true, canWrite: true, isAdministrator: true);
        await AddCompanyScopeAsync(context, accountId, actor.Id, companyB, canRead: true, canWrite: true, isAdministrator: true);

        var service = new UsersService(context);

        var userId = await service.CreateClientUserAsync(new CreateClientUserRequest(
            accountId,
            companyA,
            actor.Id,
            "client@receiptfish.local",
            "Client One",
            null,
            true));

        var updated = await service.UpdateClientUserAsync(new UpdateClientUserRequest(
            userId,
            accountId,
            companyB,
            actor.Id,
            "client.updated@receiptfish.local",
            "Client Updated",
            "555-0111",
            false));

        var user = await context.Users.SingleAsync(x => x.Id == userId);
        var membership = await context.ClientCompanyMemberships.SingleAsync(x => x.ClientUserId == userId);

        Assert.True(updated);
        Assert.Equal("client.updated@receiptfish.local", user.Email);
        Assert.Equal("Client Updated", user.DisplayName);
        Assert.False(user.IsActive);
        Assert.Equal(companyB, membership.CompanyId);
    }

    [Fact]
    public async Task UpdateClientUserAsync_Throws_WhenActorMissingWriteScope()
    {
        await using var context = CreateContext();
        var accountId = await CreateAccountAsync(context, "users-no-update");
        var companyId = await CreateCompanyAsync(context, accountId, "Company A");
        var actor = await CreateAccountantAsync(context, accountId, "users-no-update-actor");
        await AddCompanyScopeAsync(context, accountId, actor.Id, companyId, canRead: true, canWrite: false, isAdministrator: false);

        var service = new UsersService(context);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.UpdateClientUserAsync(new UpdateClientUserRequest(
            "missing-user",
            accountId,
            companyId,
            actor.Id,
            "missing@receiptfish.local",
            "Missing",
            null,
            true)));
    }

    [Fact]
    public async Task GetAccessibleCompaniesAsync_ReturnsOnlyReadableCompaniesWithScopedManagementFlag()
    {
        await using var context = CreateContext();
        var accountId = await CreateAccountAsync(context, "selector");
        var adminCompany = await CreateCompanyAsync(context, accountId, "Admin");
        var readCompany = await CreateCompanyAsync(context, accountId, "Read");
        var hiddenCompany = await CreateCompanyAsync(context, accountId, "Hidden");
        var actor = await CreateAccountantAsync(context, accountId, "selector-actor");
        await AddCompanyScopeAsync(context, accountId, actor.Id, adminCompany, true, true, true);
        await AddCompanyScopeAsync(context, accountId, actor.Id, readCompany, true, false, false);
        var service = new UsersService(context);

        var companies = await service.GetAccessibleCompaniesAsync(accountId, actor.Id);

        Assert.Equal(2, companies.Count);
        Assert.True(Assert.Single(companies, x => x.CompanyId == adminCompany).CanManageUsers);
        Assert.False(Assert.Single(companies, x => x.CompanyId == readCompany).CanManageUsers);
        Assert.DoesNotContain(companies, x => x.CompanyId == hiddenCompany);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.GetClientUsersAsync(accountId, hiddenCompany, actor.Id));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.CreateClientUserAsync(
            new CreateClientUserRequest(accountId, hiddenCompany, actor.Id, "hidden@example.com", "Hidden", null, true)));
    }

    [Fact]
    public async Task CreateClientUserAsync_RejectsNonAdminEvenWithWriteFlag()
    {
        await using var context = CreateContext();
        var accountId = await CreateAccountAsync(context, "non-admin");
        var company = await CreateCompanyAsync(context, accountId, "Company");
        var actor = await CreateAccountantAsync(context, accountId, "non-admin-actor");
        await AddCompanyScopeAsync(context, accountId, actor.Id, company, true, true, false);
        var service = new UsersService(context);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.CreateClientUserAsync(
            new CreateClientUserRequest(accountId, company, actor.Id, "client@example.com", "Client", null, true)));
    }

    [Fact]
    public async Task UpdateClientUserAsync_RejectsTransferWithoutSourceAndDestinationAdministration()
    {
        await using var context = CreateContext();
        var accountId = await CreateAccountAsync(context, "transfer");
        var source = await CreateCompanyAsync(context, accountId, "Source");
        var destination = await CreateCompanyAsync(context, accountId, "Destination");
        var creator = await CreateAccountantAsync(context, accountId, "transfer-creator");
        var actor = await CreateAccountantAsync(context, accountId, "transfer-actor");
        await AddCompanyScopeAsync(context, accountId, creator.Id, source, true, true, true);
        await AddCompanyScopeAsync(context, accountId, actor.Id, destination, true, true, true);
        var service = new UsersService(context);
        var userId = await service.CreateClientUserAsync(new CreateClientUserRequest(accountId, source, creator.Id, "transfer@example.com", "Original", null, true));
        var request = new UpdateClientUserRequest(userId, accountId, destination, actor.Id, "changed@example.com", "Changed", null, true);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.UpdateClientUserAsync(request));
        Assert.Equal("Original", (await context.Users.SingleAsync(x => x.Id == userId)).DisplayName);
        Assert.Equal(source, (await context.ClientCompanyMemberships.SingleAsync(x => x.ClientUserId == userId)).CompanyId);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.UpdateClientUserAsync(request with { ActorId = creator.Id }));
    }

    [Fact]
    public async Task GetAccessibleCompaniesAsync_RejectsInactiveClientAndCrossTenantActors()
    {
        await using var context = CreateContext();
        var accountId = await CreateAccountAsync(context, "account-one");
        var otherId = await CreateAccountAsync(context, "account-two");
        var actor = await CreateAccountantAsync(context, accountId, "inactive-actor");
        var service = new UsersService(context);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.GetAccessibleCompaniesAsync(otherId, actor.Id));
        actor.IsActive = false;
        await context.SaveChangesAsync();
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.GetAccessibleCompaniesAsync(accountId, actor.Id));
        actor.IsActive = true;
        actor.RoleType = RoleType.Client;
        await context.SaveChangesAsync();
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => service.GetAccessibleCompaniesAsync(accountId, actor.Id));
    }

    [Fact]
    public async Task UpdateClientUserAsync_RejectsAmbiguousMembershipWithoutChangingUser()
    {
        await using var context = CreateContext();
        var accountId = await CreateAccountAsync(context, "multi-membership");
        var companyA = await CreateCompanyAsync(context, accountId, "A");
        var companyB = await CreateCompanyAsync(context, accountId, "B");
        var actor = await CreateAccountantAsync(context, accountId, "multi-actor");
        await AddCompanyScopeAsync(context, accountId, actor.Id, companyA, true, true, true);
        var service = new UsersService(context);
        var userId = await service.CreateClientUserAsync(new CreateClientUserRequest(accountId, companyA, actor.Id, "multi@example.com", "Original", null, true));
        context.ClientCompanyMemberships.Add(new ClientCompanyMembership { AccountId = accountId, CompanyId = companyB, ClientUserId = userId, CreatedUtc = DateTimeOffset.UtcNow });
        await context.SaveChangesAsync();
        await Assert.ThrowsAsync<ClientMembershipException>(() => service.UpdateClientUserAsync(
            new UpdateClientUserRequest(userId, accountId, companyA, actor.Id, "changed@example.com", "Changed", null, true)));
        Assert.Equal("Original", (await context.Users.SingleAsync(x => x.Id == userId)).DisplayName);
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

    private static async Task AddCompanyScopeAsync(AppDbContext context, long accountId, string userId, long companyId, bool canRead, bool canWrite, bool isAdministrator)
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
            .UseInMemoryDatabase($"users-service-{Guid.NewGuid():N}")
            .Options;

        return new AppDbContext(options);
    }
}
