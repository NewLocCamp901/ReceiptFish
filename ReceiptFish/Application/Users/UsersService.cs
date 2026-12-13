using Microsoft.EntityFrameworkCore;
using ReceiptFish.Web.Application.Abstractions;
using ReceiptFish.Web.Infrastructure.Identity;
using ReceiptFish.Web.Infrastructure.Persistence.Entities;
using ReceiptFish.Web.Infrastructure.Persistence.Enums;

namespace ReceiptFish.Web.Application.Users;

public sealed class UsersService(IApplicationDbContext dbContext) : IUsersService
{
    public async Task<IReadOnlyList<UserManagementCompany>> GetAccessibleCompaniesAsync(long accountId, string actorId, CancellationToken cancellationToken = default)
    {
        await GetAccountantActorAsync(accountId, actorId, cancellationToken);
        var scopes = await GetCompanyScopesAsync(accountId, actorId, cancellationToken);
        var readableIds = scopes.Where(x => x.CanRead || x.IsAdministrator)
            .Select(x => x.ScopeCompanyId!.Value).Distinct().ToList();
        var adminIds = scopes.Where(x => x.IsAdministrator)
            .Select(x => x.ScopeCompanyId!.Value).ToHashSet();
        var companies = await dbContext.Companies.AsNoTracking()
            .Where(x => x.AccountId == accountId && readableIds.Contains(x.CompanyId))
            .OrderBy(x => x.Name)
            .Select(x => new { x.CompanyId, x.Name, x.IsActive })
            .ToListAsync(cancellationToken);
        return companies.Select(x => new UserManagementCompany(x.CompanyId, x.Name, x.IsActive, adminIds.Contains(x.CompanyId))).ToList();
    }

    public async Task<IReadOnlyList<ClientUserSummary>> GetClientUsersAsync(long accountId, long companyId, string actorId, CancellationToken cancellationToken = default)
    {
        await EnsureCompanyExistsAsync(accountId, companyId, cancellationToken);
        var actor = await GetAccountantActorAsync(accountId, actorId, cancellationToken);

        if (!await CanReadCompanyAsync(accountId, companyId, actorId, cancellationToken))
        {
            throw new UnauthorizedAccessException($"User {actor.Id} does not have read access to company {companyId} in account {accountId}.");
        }

        return await dbContext.ClientCompanyMemberships
            .AsNoTracking()
            .Where(x => x.AccountId == accountId && x.CompanyId == companyId)
            .Join(
                dbContext.Users.AsNoTracking(),
                membership => membership.ClientUserId,
                user => user.Id,
                (membership, user) => new { membership, user })
            .Where(x => x.user.AccountId == accountId && x.user.RoleType == RoleType.Client)
            .OrderBy(x => x.user.DisplayName)
            .Select(x => new ClientUserSummary(
                x.user.Id,
                x.user.AccountId,
                x.membership.CompanyId,
                x.user.Email ?? string.Empty,
                x.user.DisplayName,
                x.user.PhoneNumber,
                x.user.IsActive,
                x.user.CreatedUtc,
                x.user.UpdatedUtc))
            .ToListAsync(cancellationToken);
    }

    public async Task<string> CreateClientUserAsync(CreateClientUserRequest request, CancellationToken cancellationToken = default)
    {
        var accountExists = await dbContext.Accounts
            .AnyAsync(x => x.AccountId == request.AccountId, cancellationToken);

        if (!accountExists)
        {
            throw new InvalidOperationException($"Account {request.AccountId} was not found.");
        }

        await EnsureCompanyExistsAsync(request.AccountId, request.CompanyId, cancellationToken);
        var actor = await GetAccountantActorAsync(request.AccountId, request.ActorId, cancellationToken);

        if (!await CanWriteCompanyAsync(request.AccountId, request.CompanyId, request.ActorId, cancellationToken))
        {
            throw new UnauthorizedAccessException($"User {actor.Id} does not have write access to company {request.CompanyId} in account {request.AccountId}.");
        }

        var now = DateTimeOffset.UtcNow;
        var user = new ApplicationUser
        {
            AccountId = request.AccountId,
            RoleType = RoleType.Client,
            Email = request.Email,
            UserName = request.Email,
            NormalizedEmail = request.Email.ToUpperInvariant(),
            NormalizedUserName = request.Email.ToUpperInvariant(),
            DisplayName = request.DisplayName,
            PhoneNumber = request.PhoneNumber,
            IsActive = request.IsActive,
            CreatedUtc = now,
            UpdatedUtc = now
        };

        dbContext.Users.Add(user);
        dbContext.ClientCompanyMemberships.Add(new ClientCompanyMembership
        {
            AccountId = request.AccountId,
            ClientUserId = user.Id,
            CompanyId = request.CompanyId,
            CreatedUtc = now
        });

        await dbContext.SaveChangesAsync(cancellationToken);

        return user.Id;
    }

    public async Task<bool> UpdateClientUserAsync(UpdateClientUserRequest request, CancellationToken cancellationToken = default)
    {
        await EnsureCompanyExistsAsync(request.AccountId, request.CompanyId, cancellationToken);
        var actor = await GetAccountantActorAsync(request.AccountId, request.ActorId, cancellationToken);

        if (!await CanWriteCompanyAsync(request.AccountId, request.CompanyId, request.ActorId, cancellationToken))
        {
            throw new UnauthorizedAccessException($"User {actor.Id} does not have write access to company {request.CompanyId} in account {request.AccountId}.");
        }

        var user = await dbContext.Users
            .SingleOrDefaultAsync(
                x => x.Id == request.UserId && x.AccountId == request.AccountId && x.RoleType == RoleType.Client,
                cancellationToken);

        if (user is null)
        {
            return false;
        }

        var memberships = await dbContext.ClientCompanyMemberships
            .Where(x => x.AccountId == request.AccountId && x.ClientUserId == request.UserId)
            .ToListAsync(cancellationToken);

        if (memberships.Count != 1)
        {
            throw new ClientMembershipException("The client must have exactly one company membership before it can be updated.");
        }

        var membership = memberships[0];
        if (!await CanWriteCompanyAsync(request.AccountId, membership.CompanyId, request.ActorId, cancellationToken))
        {
            throw new UnauthorizedAccessException($"User {actor.Id} does not have administrator access to the client's current company.");
        }

        user.Email = request.Email;
        user.UserName = request.Email;
        user.NormalizedEmail = request.Email.ToUpperInvariant();
        user.NormalizedUserName = request.Email.ToUpperInvariant();
        user.DisplayName = request.DisplayName;
        user.PhoneNumber = request.PhoneNumber;
        user.IsActive = request.IsActive;
        user.UpdatedUtc = DateTimeOffset.UtcNow;

        membership.CompanyId = request.CompanyId;

        await dbContext.SaveChangesAsync(cancellationToken);

        return true;
    }

    private async Task EnsureCompanyExistsAsync(long accountId, long companyId, CancellationToken cancellationToken)
    {
        var companyExists = await dbContext.Companies
            .AnyAsync(x => x.AccountId == accountId && x.CompanyId == companyId, cancellationToken);

        if (!companyExists)
        {
            throw new InvalidOperationException($"Company {companyId} for account {accountId} was not found.");
        }
    }

    private async Task<ApplicationUser> GetAccountantActorAsync(long accountId, string actorId, CancellationToken cancellationToken)
    {
        var actor = await dbContext.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == actorId && x.AccountId == accountId && x.IsActive, cancellationToken);

        if (actor is null)
        {
            throw new UnauthorizedAccessException($"User {actorId} is not valid for account {accountId}.");
        }

        if (actor.RoleType != RoleType.Accountant)
        {
            throw new UnauthorizedAccessException($"User {actorId} is not allowed to manage users.");
        }

        return actor;
    }

    private async Task<bool> CanReadCompanyAsync(long accountId, long companyId, string actorId, CancellationToken cancellationToken)
    {
        var scopes = await GetCompanyScopesAsync(accountId, actorId, cancellationToken);

        return scopes.Any(x => x.ScopeCompanyId == companyId && (x.IsAdministrator || x.CanRead));
    }

    private async Task<bool> CanWriteCompanyAsync(long accountId, long companyId, string actorId, CancellationToken cancellationToken)
    {
        var scopes = await GetCompanyScopesAsync(accountId, actorId, cancellationToken);

        return scopes.Any(x => x.ScopeCompanyId == companyId && x.IsAdministrator);
    }

    private async Task<List<UserPermissionScope>> GetCompanyScopesAsync(long accountId, string actorId, CancellationToken cancellationToken)
    {
        return await dbContext.UserPermissionScopes
            .AsNoTracking()
            .Where(x =>
                x.AccountId == accountId &&
                x.UserId == actorId &&
                x.ScopeType == PermissionScopeType.Company &&
                x.ScopeCompanyId != null)
            .ToListAsync(cancellationToken);
    }
}
