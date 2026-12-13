using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ReceiptFish.Web.Application.IntakeStatus;

namespace ReceiptFish.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/intake-status")]
public sealed class IntakeStatusController(IIntakeStatusService intakeStatusService) : ControllerBase
{
    [HttpGet("feed")]
    [ProducesResponseType<IReadOnlyList<IntakeStatusItemApiResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<IntakeStatusItemApiResponse>>> GetFeed(
        [FromQuery, Range(1, long.MaxValue)] long accountId,
        [FromQuery, Range(1, long.MaxValue)] long? companyId,
        [FromQuery, Range(1, 200)] int take = 50,
        CancellationToken cancellationToken = default)
    {
        if (!TryResolveActorId(out var actorId))
        {
            return Forbid();
        }

        try
        {
            var items = await intakeStatusService.GetFeedAsync(
                new IntakeStatusFeedRequest(accountId, actorId, companyId, take),
                cancellationToken);

            return Ok(items.Select(x => new IntakeStatusItemApiResponse(
                x.Channel,
                x.MessageId,
                x.CompanyId,
                x.Sender,
                x.ProcessingStatus,
                x.ReceivedUtc,
                x.ProcessedUtc,
                x.PreviewText,
                x.ErrorMessage)).ToList());
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    private bool TryResolveActorId(out string actorId)
    {
        actorId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        return !string.IsNullOrWhiteSpace(actorId);
    }
}

public sealed record IntakeStatusItemApiResponse(
    string Channel,
    long MessageId,
    long CompanyId,
    string Sender,
    string ProcessingStatus,
    DateTimeOffset ReceivedUtc,
    DateTimeOffset? ProcessedUtc,
    string PreviewText,
    string? ErrorMessage);
