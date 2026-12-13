using Microsoft.EntityFrameworkCore;
using ReceiptFish.Web.Application.Abstractions;
using ReceiptFish.Web.Infrastructure.Identity;
using ReceiptFish.Web.Infrastructure.Persistence.Enums;

namespace ReceiptFish.Web.Application.Reports;

public sealed class ReportsService(IApplicationDbContext dbContext) : IReportsService
{
    public async Task<ReportsSummary> GetSummaryAsync(ReportsRequest request, CancellationToken cancellationToken = default)
    {
        if (request.EndUtc < request.StartUtc)
        {
            throw new ArgumentException("The report end date must be on or after the start date.", nameof(request));
        }

        var actor = await dbContext.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == request.ActorId && x.AccountId == request.AccountId && x.IsActive, cancellationToken);

        if (actor is null)
        {
            throw new UnauthorizedAccessException($"User {request.ActorId} is not valid for account {request.AccountId}.");
        }

        var companyIds = await GetReadableCompanyIdsAsync(request.AccountId, actor, cancellationToken);
        if (companyIds.Count == 0)
        {
            throw new UnauthorizedAccessException($"User {actor.Id} does not have report access to any company in account {request.AccountId}.");
        }

        var startUtc = request.StartUtc.ToUniversalTime();
        var endUtc = request.EndUtc.ToUniversalTime();
        var images = dbContext.Images
            .AsNoTracking()
            .Where(x => x.AccountId == request.AccountId &&
                        companyIds.Contains(x.CompanyId) &&
                        x.UploadedUtc >= startUtc &&
                        x.UploadedUtc <= endUtc);

        var totalUploads = await images.LongCountAsync(cancellationToken);
        var totalBytes = await images.Select(x => (long?)x.FileSizeBytes).SumAsync(cancellationToken) ?? 0;

        var companyTotals = await images
            .GroupBy(x => x.CompanyId)
            .Select(group => new
            {
                CompanyId = group.Key,
                UploadCount = group.Count(),
                TotalBytes = group.Sum(x => x.FileSizeBytes)
            })
            .ToListAsync(cancellationToken);
        var companyNames = await dbContext.Companies
            .AsNoTracking()
            .Where(x => x.AccountId == request.AccountId && companyIds.Contains(x.CompanyId))
            .ToDictionaryAsync(x => x.CompanyId, x => x.Name, cancellationToken);
        var companyActivity = companyTotals
            .Where(x => companyNames.ContainsKey(x.CompanyId))
            .Select(x => new CompanyActivitySummary(x.CompanyId, companyNames[x.CompanyId], x.UploadCount, x.TotalBytes))
            .OrderBy(x => x.CompanyName)
            .ToList();

        var userTotals = await images
            .GroupBy(x => x.UploadedByUserId)
            .Select(group => new
            {
                UserId = group.Key,
                UploadCount = group.Count(),
                TotalBytes = group.Sum(x => x.FileSizeBytes)
            })
            .ToListAsync(cancellationToken);
        var userIds = userTotals.Select(x => x.UserId).ToList();
        var userNames = await dbContext.Users
            .AsNoTracking()
            .Where(x => x.AccountId == request.AccountId && userIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, x => x.DisplayName, cancellationToken);
        var userActivity = userTotals
            .Where(x => userNames.ContainsKey(x.UserId))
            .Select(x => new UserActivitySummary(
                x.UserId,
                string.IsNullOrWhiteSpace(userNames[x.UserId]) ? x.UserId : userNames[x.UserId],
                x.UploadCount,
                x.TotalBytes))
            .OrderBy(x => x.DisplayName)
            .ThenBy(x => x.UserId)
            .ToList();

        var monthlyPoints = new List<MonthlyUploadPointsSummary>();
        if (actor.RoleType == RoleType.Accountant)
        {
            var months = GetMonthsInRange(startUtc, endUtc);
            var pointTotals = await dbContext.UploadPointsMonthlies
                .AsNoTracking()
                .Where(x => x.AccountId == request.AccountId && months.Contains(x.YearMonth))
                .ToDictionaryAsync(x => x.YearMonth, x => x.PointsTotal, cancellationToken);

            monthlyPoints.AddRange(months.Select(month => new MonthlyUploadPointsSummary(
                month,
                pointTotals.TryGetValue(month, out var points) ? points : 0)));
        }

        return new ReportsSummary(startUtc, endUtc, totalUploads, totalBytes, companyActivity, userActivity, monthlyPoints);
    }

    private async Task<List<long>> GetReadableCompanyIdsAsync(
        long accountId,
        ApplicationUser actor,
        CancellationToken cancellationToken)
    {
        if (actor.RoleType == RoleType.Client)
        {
            return await dbContext.ClientCompanyMemberships
                .AsNoTracking()
                .Where(x => x.AccountId == accountId && x.ClientUserId == actor.Id)
                .Select(x => x.CompanyId)
                .Distinct()
                .ToListAsync(cancellationToken);
        }

        return await dbContext.UserPermissionScopes
            .AsNoTracking()
            .Where(x => x.AccountId == accountId &&
                        x.UserId == actor.Id &&
                        x.ScopeType == PermissionScopeType.Company &&
                        x.ScopeCompanyId != null &&
                        (x.CanRead || x.CanWrite || x.IsAdministrator))
            .Select(x => x.ScopeCompanyId!.Value)
            .Distinct()
            .ToListAsync(cancellationToken);
    }

    private static List<string> GetMonthsInRange(DateTimeOffset startUtc, DateTimeOffset endUtc)
    {
        var month = new DateTime(startUtc.Year, startUtc.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var lastMonth = new DateTime(endUtc.Year, endUtc.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        var months = new List<string>();

        while (month <= lastMonth)
        {
            months.Add($"{month.Year:D4}-{month.Month:D2}");
            month = month.AddMonths(1);
        }

        return months;
    }
}
