namespace ReceiptFish.Web.Application.Reports;

public interface IReportsService
{
    Task<ReportsSummary> GetSummaryAsync(ReportsRequest request, CancellationToken cancellationToken = default);
}

public sealed record ReportsRequest(
    long AccountId,
    string ActorId,
    DateTimeOffset StartUtc,
    DateTimeOffset EndUtc);

public sealed record ReportsSummary(
    DateTimeOffset StartUtc,
    DateTimeOffset EndUtc,
    long TotalUploads,
    long TotalBytes,
    IReadOnlyList<CompanyActivitySummary> Companies,
    IReadOnlyList<UserActivitySummary> Users,
    IReadOnlyList<MonthlyUploadPointsSummary> MonthlyUploadPoints);

public sealed record CompanyActivitySummary(
    long CompanyId,
    string CompanyName,
    long UploadCount,
    long TotalBytes);

public sealed record UserActivitySummary(
    string UserId,
    string DisplayName,
    long UploadCount,
    long TotalBytes);

public sealed record MonthlyUploadPointsSummary(string YearMonth, int PointsTotal);
