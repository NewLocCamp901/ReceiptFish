namespace ReceiptFish.Web.Application.Reports;

public interface IReportsService
{
    Task<ReportsSummaryResponse> GetSummaryAsync(ReportsSummaryRequest request, CancellationToken cancellationToken = default);
}

public sealed record ReportsSummaryRequest(
    long AccountId,
    string ActorId,
    DateTimeOffset FromUtc,
    DateTimeOffset ToUtc,
    long? CompanyId);

public sealed record ReportsSummaryResponse(
    DateTimeOffset FromUtc,
    DateTimeOffset ToUtc,
    IReadOnlyList<CompanyActivitySummary> CompanyActivity,
    IReadOnlyList<UserActivitySummary> UserActivity,
    IReadOnlyList<MonthlyUploadPointsSummary> MonthlyUploadPoints,
    int TotalUploadPoints);

public sealed record CompanyActivitySummary(
    long CompanyId,
    string CompanyName,
    int ImagesUploaded,
    long TotalBytes);

public sealed record UserActivitySummary(
    string UserId,
    string DisplayName,
    string Email,
    int ImagesUploaded,
    long TotalBytes);

public sealed record MonthlyUploadPointsSummary(
    string YearMonth,
    int PointsTotal);
