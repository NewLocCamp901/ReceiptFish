using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ReceiptFish.Web.Application.Uploads;

namespace ReceiptFish.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/uploads")]
public sealed class UploadsController(IUploadsService uploadsService) : ControllerBase
{
    [HttpPost("intents")]
    [ProducesResponseType<UploadIntentApiResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UploadIntentApiResponse>> CreateIntent(
        [FromBody] CreateUploadIntentApiRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryResolveActorId(out var actorId))
        {
            return Forbid();
        }

        try
        {
            var result = await uploadsService.CreateUploadIntentAsync(new CreateUploadIntentRequest(
                request.AccountId,
                request.CompanyId,
                actorId,
                request.FileName,
                request.ContentType,
                request.FileSizeBytes,
                request.Notes), cancellationToken);

            return Ok(new UploadIntentApiResponse(
                result.StorageProvider,
                result.BucketName,
                result.ObjectKey,
                result.UploadUrl,
                result.ExpiresUtc,
                result.MaxFileSizeBytes));
        }
        catch (ArgumentException ex)
        {
            return ValidationProblem(ex.Message);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Upload resource was not found.",
                Detail = ex.Message,
                Status = StatusCodes.Status404NotFound
            });
        }
    }

    [HttpPost("finalize")]
    [ProducesResponseType<UploadApiResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<UploadApiResponse>> Finalize(
        [FromBody] FinalizeUploadApiRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryResolveActorId(out var actorId))
        {
            return Forbid();
        }

        try
        {
            var result = await uploadsService.FinalizeUploadAsync(new FinalizeUploadRequest(
                request.AccountId,
                request.CompanyId,
                actorId,
                request.FileName,
                request.ContentType,
                request.FileSizeBytes,
                request.ObjectKey,
                request.Notes), cancellationToken);

            if (result is null)
            {
                return NotFound();
            }

            return Ok(ToApiResponse(result));
        }
        catch (ArgumentException ex)
        {
            return ValidationProblem(ex.Message);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (InvalidOperationException ex)
        {
            return NotFound(new ProblemDetails
            {
                Title = "Upload resource was not found.",
                Detail = ex.Message,
                Status = StatusCodes.Status404NotFound
            });
        }
    }

    [HttpGet]
    [ProducesResponseType<IReadOnlyList<UploadApiResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<UploadApiResponse>>> GetRecent(
        [FromQuery, Range(1, long.MaxValue)] long accountId,
        [FromQuery, Range(1, long.MaxValue)] long? companyId,
        CancellationToken cancellationToken)
    {
        if (!TryResolveActorId(out var actorId))
        {
            return Forbid();
        }

        try
        {
            var result = await uploadsService.ListRecentUploadsAsync(accountId, companyId, actorId, cancellationToken);
            return Ok(result.Select(ToApiResponse).ToList());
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

    private static UploadApiResponse ToApiResponse(UploadSummary value)
    {
        return new UploadApiResponse(
            value.ImageId,
            value.AccountId,
            value.CompanyId,
            value.FileName,
            value.ContentType,
            value.FileSizeBytes,
            value.StorageProvider,
            value.BucketName,
            value.ObjectKey,
            value.StorageVersionId,
            value.Notes,
            value.UploadPoints,
            value.UploadedUtc);
    }
}

public sealed record CreateUploadIntentApiRequest(
    [property: Range(1, long.MaxValue)] long AccountId,
    [property: Range(1, long.MaxValue)] long CompanyId,
    [property: Required] string FileName,
    [property: Required] string ContentType,
    [property: Range(1, UploadsService.MaxFileSizeBytes)] long FileSizeBytes,
    string? Notes);

public sealed record UploadIntentApiResponse(
    string StorageProvider,
    string BucketName,
    string ObjectKey,
    string UploadUrl,
    DateTimeOffset ExpiresUtc,
    long MaxFileSizeBytes);

public sealed record FinalizeUploadApiRequest(
    [property: Range(1, long.MaxValue)] long AccountId,
    [property: Range(1, long.MaxValue)] long CompanyId,
    [property: Required] string FileName,
    [property: Required] string ContentType,
    [property: Range(1, UploadsService.MaxFileSizeBytes)] long FileSizeBytes,
    [property: Required] string ObjectKey,
    string? Notes);

public sealed record UploadApiResponse(
    long ImageId,
    long AccountId,
    long CompanyId,
    string FileName,
    string ContentType,
    long FileSizeBytes,
    string StorageProvider,
    string BucketName,
    string ObjectKey,
    string? StorageVersionId,
    string Notes,
    int UploadPoints,
    DateTimeOffset UploadedUtc);
