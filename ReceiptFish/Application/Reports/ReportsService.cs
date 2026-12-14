using Microsoft.EntityFrameworkCore;
using ReceiptFish.Web.Application.Abstractions;
using ReceiptFish.Web.Infrastructure.Persistence.Entities;
using ReceiptFish.Web.Infrastructure.Persistence.Enums;

namespace ReceiptFish.Web.Application.Reports;

public sealed class ReportsService(IApplicationDbContext dbContext) : IReportsService
{
    public async Task<ReportsSummaryResponse> GetSummaryAsync(ReportsSummaryRequest request, CancellationToken cancellationToken = default)
    {
        ValidateRange(request.FromUtc, request.ToUtc);

        var actor = await GetActorAsync(request.AccountId, request.ActorId, cancellationToken);
        var readableCompanyIds = await GetReadableCompanyIdsAsync(actor, request.AccountId, cancellationToken);

        if (request.CompanyId.HasValue && !readableCompanyIds.Contains(request.CompanyId.Value))
        {
            throw new UnauthorizedAccessException("The actor does not have read access to the selected company.");
        }

        var companyScope = request.CompanyId.HasValue
            ? [request.CompanyId.Value]
            : readableCompanyIds;

        var imagesQuery = dbContext.Images
            .AsNoTracking()
            .Where(x =>
                x.AccountId == request.AccountId &&
                companyScope.Contains(x.CompanyId) &&
                x.UploadedUtc >= request.FromUtc &&
                x.UploadedUtc <= request.ToUtc);

        var companyNames = await dbContext.Companies
            .AsNoTracking()
            .Where(x => x.AccountId == request.AccountId && companyScope.Contains(x.CompanyId))
            .ToDictionaryAsync(x => x.CompanyId, x => x.Name, cancellationToken);

        var companyActivity = await imagesQuery
            .GroupBy(x => x.CompanyId)
            .Select(g => new
            {
                CompanyId = g.Key,
                ImagesUploaded = g.Count(),
                TotalBytes = g.Sum(x => x.FileSizeBytes)
            })
            .ToListAsync(cancellationToken);

        var userNames = await dbContext.Users
            .AsNoTracking()
            .Where(x => x.AccountId == request.AccountId)
            .ToDictionaryAsync(x => x.Id, x => new { x.DisplayName, Email = x.Email ?? string.Empty }, cancellationToken);

        var userActivity = await imagesQuery
            .GroupBy(x => x.UploadedByUserId)
            .Select(g => new
            {
                UserId = g.Key,
                ImagesUploaded = g.Count(),
                TotalBytes = g.Sum(x => x.FileSizeBytes)
            })
            .ToListAsync(cancellationToken);

        var startMonth = request.FromUtc.ToString("yyyy-MM");
        var endMonth = request.ToUtc.ToString("yyyy-MM");

        var monthlyPoints = await dbContext.UploadPointsMonthlies
            .AsNoTracking()
            .Where(x => x.AccountId == request.AccountId)
            .Where(x => x.YearMonth.CompareTo(startMonth) >= 0 && x.YearMonth.CompareTo(endMonth) <= 0)
            .OrderBy(x => x.YearMonth)
            .Select(x => new MonthlyUploadPointsSummary(x.YearMonth, x.PointsTotal))
            .ToListAsync(cancellationToken);

        return new ReportsSummaryResponse(
            request.FromUtc,
            request.ToUtc,
            companyActivity
                .Select(x => new CompanyActivitySummary(
                    x.CompanyId,
                    companyNames.TryGetValue(x.CompanyId, out var name) ? name : $"Company {x.CompanyId}",
                    x.ImagesUploaded,
                    x.TotalBytes))
                .OrderByDescending(x => x.ImagesUploaded)
                .ThenBy(x => x.CompanyName)
                .ToList(),
            userActivity
                .Select(x => new UserActivitySummary(
                    x.UserId,
                    userNames.TryGetValue(x.UserId, out var user) ? user.DisplayName : x.UserId,
                    userNames.TryGetValue(x.UserId, out var user2) ? user2.Email : string.Empty,
                    x.ImagesUploaded,
                    x.TotalBytes))
                .OrderByDescending(x => x.ImagesUploaded)
                .ThenBy(x => x.DisplayName)
                .ToList(),
            monthlyPoints,
            monthlyPoints.Sum(x => x.PointsTotal));
    }

    private static void ValidateRange(DateTimeOffset fromUtc, DateTimeOffset toUtc)
    {
        if (fromUtc > toUtc)
        {
            throw new ArgumentException("FromUtc must be less than or equal to ToUtc.");
        }
    }

    private async Task<Infrastructure.Identity.ApplicationUser> GetActorAsync(long accountId, string actorId, CancellationToken cancellationToken)
    {
        var actor = await dbContext.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.AccountId == accountId && x.Id == actorId && x.IsActive, cancellationToken);

        if (actor is null)
        {
            throw new UnauthorizedAccessException("The actor is invalid or inactive.");
        }

        return actor;
    }

    private async Task<HashSet<long>> GetReadableCompanyIdsAsync(Infrastructure.Identity.ApplicationUser actor, long accountId, CancellationToken cancellationToken)
    {
        if (actor.RoleType == RoleType.Client)
        {
            return await dbContext.ClientCompanyMemberships
                .AsNoTracking()
                .Where(x => x.AccountId == accountId && x.ClientUserId == actor.Id)
                .Select(x => x.CompanyId)
                .ToHashSetAsync(cancellationToken);
        }

        return await dbContext.UserPermissionScopes
            .AsNoTracking()
            .Where(x =>
                x.AccountId == accountId &&
                x.UserId == actor.Id &&
                x.ScopeType == PermissionScopeType.Company &&
                x.ScopeCompanyId != null &&
                (x.CanRead || x.IsAdministrator))
            .Select(x => x.ScopeCompanyId!.Value)
            .ToHashSetAsync(cancellationToken);
    }


}
