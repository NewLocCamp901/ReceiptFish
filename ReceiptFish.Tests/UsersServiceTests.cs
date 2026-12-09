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
        await AddCompanyScopeAsync(context, accountId, actor.Id, companyId, canRead: true, canWrite: true, isAdministrator: false);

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
        await AddCompanyScopeAsync(context, accountId, actor.Id, companyA, canRead: true, canWrite: true, isAdministrator: false);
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
        await AddCompanyScopeAsync(context, accountId, actor.Id, companyA, canRead: true, canWrite: true, isAdministrator: false);
        await AddCompanyScopeAsync(context, accountId, actor.Id, companyB, canRead: true, canWrite: true, isAdministrator: false);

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
