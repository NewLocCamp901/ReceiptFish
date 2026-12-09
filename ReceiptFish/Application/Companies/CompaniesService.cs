using Microsoft.EntityFrameworkCore;
using ReceiptFish.Web.Application.Abstractions;
using ReceiptFish.Web.Infrastructure.Persistence.Entities;
using ReceiptFish.Web.Infrastructure.Persistence.Enums;

namespace ReceiptFish.Web.Application.Companies;

public sealed class CompaniesService(IApplicationDbContext dbContext) : ICompaniesService
{
    public async Task<IReadOnlyList<CompanySummary>> GetCompaniesAsync(long accountId, string actorId, CancellationToken cancellationToken = default)
    {
        await EnsureAccountExistsAsync(accountId, cancellationToken);

        var actor = await GetAccountantActorAsync(accountId, actorId, cancellationToken);
        var companyScopes = await GetCompanyScopesAsync(accountId, actorId, cancellationToken);

        var isAdmin = companyScopes.Any(x => x.IsAdministrator);
        var readableCompanyIds = companyScopes
            .Where(x => x.CanRead || x.IsAdministrator)
            .Select(x => x.ScopeCompanyId!.Value)
            .ToHashSet();

        if (!isAdmin && readableCompanyIds.Count == 0)
        {
            throw new UnauthorizedAccessException($"User {actor.Id} does not have read access to companies in account {accountId}.");
        }

        var query = dbContext.Companies
            .AsNoTracking()
            .Where(x => x.AccountId == accountId);

        if (!isAdmin)
        {
            query = query.Where(x => readableCompanyIds.Contains(x.CompanyId));
        }

        return await query
            .OrderBy(x => x.Name)
            .Select(x => new CompanySummary(
                x.CompanyId,
                x.AccountId,
                x.Name,
                x.Notes,
                x.IsActive,
                x.CreatedUtc,
                x.UpdatedUtc))
            .ToListAsync(cancellationToken);
    }

    public async Task<long> CreateCompanyAsync(CreateCompanyRequest request, CancellationToken cancellationToken = default)
    {
        await EnsureAccountExistsAsync(request.AccountId, cancellationToken);

        var actor = await GetAccountantActorAsync(request.AccountId, request.ActorId, cancellationToken);
        var companyScopes = await GetCompanyScopesAsync(request.AccountId, request.ActorId, cancellationToken);

        if (!companyScopes.Any(x => x.IsAdministrator))
        {
            throw new UnauthorizedAccessException($"User {actor.Id} does not have administrator access to create companies in account {request.AccountId}.");
        }

        var now = DateTimeOffset.UtcNow;

        var company = new Company
        {
            AccountId = request.AccountId,
            Name = request.Name,
            Notes = request.Notes,
            IsActive = request.IsActive,
            CreatedUtc = now,
            UpdatedUtc = now
        };

        dbContext.Companies.Add(company);
        await dbContext.SaveChangesAsync(cancellationToken);

        return company.CompanyId;
    }

    public async Task<bool> UpdateCompanyAsync(UpdateCompanyRequest request, CancellationToken cancellationToken = default)
    {
        await EnsureAccountExistsAsync(request.AccountId, cancellationToken);

        var actor = await GetAccountantActorAsync(request.AccountId, request.ActorId, cancellationToken);
        var companyScopes = await GetCompanyScopesAsync(request.AccountId, request.ActorId, cancellationToken);

        var isAdmin = companyScopes.Any(x => x.IsAdministrator);
        var canWriteCompany = companyScopes.Any(x =>
            x.ScopeCompanyId == request.CompanyId &&
            (x.CanWrite || x.IsAdministrator));

        if (!isAdmin && !canWriteCompany)
        {
            throw new UnauthorizedAccessException($"User {actor.Id} does not have write access to company {request.CompanyId} in account {request.AccountId}.");
        }

        var company = await dbContext.Companies
            .SingleOrDefaultAsync(
                x => x.CompanyId == request.CompanyId && x.AccountId == request.AccountId,
                cancellationToken);

        if (company is null)
        {
            return false;
        }

        company.Name = request.Name;
        company.Notes = request.Notes;
        company.IsActive = request.IsActive;
        company.UpdatedUtc = DateTimeOffset.UtcNow;

        await dbContext.SaveChangesAsync(cancellationToken);

        return true;
    }

    private async Task EnsureAccountExistsAsync(long accountId, CancellationToken cancellationToken)
    {
        var accountExists = await dbContext.Accounts
            .AnyAsync(x => x.AccountId == accountId, cancellationToken);

        if (!accountExists)
        {
            throw new InvalidOperationException($"Account {accountId} was not found.");
        }
    }

    private async Task<Infrastructure.Identity.ApplicationUser> GetAccountantActorAsync(long accountId, string actorId, CancellationToken cancellationToken)
    {
        var actor = await dbContext.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == actorId && x.AccountId == accountId, cancellationToken);

        if (actor is null)
        {
            throw new UnauthorizedAccessException($"User {actorId} is not valid for account {accountId}.");
        }

        if (actor.RoleType != RoleType.Accountant)
        {
            throw new UnauthorizedAccessException($"User {actorId} is not allowed to manage companies.");
        }

        return actor;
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
