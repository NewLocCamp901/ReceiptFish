using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ReceiptFish.Web.Application.Reports;

namespace ReceiptFish.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/reports")]
public sealed class ReportsController(IReportsService reportsService) : ControllerBase
{
    [HttpGet("summary")]
    [ProducesResponseType<ReportsSummaryApiResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<ReportsSummaryApiResponse>> GetSummary(
        [FromQuery, Range(1, long.MaxValue)] long accountId,
        [FromQuery] DateTimeOffset fromUtc,
        [FromQuery] DateTimeOffset toUtc,
        [FromQuery, Range(1, long.MaxValue)] long? companyId,
        CancellationToken cancellationToken)
    {
        if (!TryResolveActorId(out var actorId))
        {
            return Forbid();
        }

        try
        {
            var result = await reportsService.GetSummaryAsync(new ReportsSummaryRequest(
                accountId,
                actorId,
                fromUtc,
                toUtc,
                companyId), cancellationToken);

            return Ok(new ReportsSummaryApiResponse(
                result.FromUtc,
                result.ToUtc,
                result.TotalUploadPoints,
                result.CompanyActivity.Select(x => new CompanyActivityApiResponse(x.CompanyId, x.CompanyName, x.ImagesUploaded, x.TotalBytes)).ToList(),
                result.UserActivity.Select(x => new UserActivityApiResponse(x.UserId, x.DisplayName, x.Email, x.ImagesUploaded, x.TotalBytes)).ToList(),
                result.MonthlyUploadPoints.Select(x => new MonthlyUploadPointsApiResponse(x.YearMonth, x.PointsTotal)).ToList()));
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (ArgumentException ex)
        {
            return ValidationProblem(ex.Message);
        }
    }

    private bool TryResolveActorId(out string actorId)
    {
        actorId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        return !string.IsNullOrWhiteSpace(actorId);
    }
}

public sealed record ReportsSummaryApiResponse(
    DateTimeOffset FromUtc,
    DateTimeOffset ToUtc,
    int TotalUploadPoints,
    IReadOnlyList<CompanyActivityApiResponse> CompanyActivity,
    IReadOnlyList<UserActivityApiResponse> UserActivity,
    IReadOnlyList<MonthlyUploadPointsApiResponse> MonthlyUploadPoints);

public sealed record CompanyActivityApiResponse(
    long CompanyId,
    string CompanyName,
    int ImagesUploaded,
    long TotalBytes);

public sealed record UserActivityApiResponse(
    string UserId,
    string DisplayName,
    string Email,
    int ImagesUploaded,
    long TotalBytes);

public sealed record MonthlyUploadPointsApiResponse(
    string YearMonth,
    int PointsTotal);
