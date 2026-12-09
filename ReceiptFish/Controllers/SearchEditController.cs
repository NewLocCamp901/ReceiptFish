using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ReceiptFish.Web.Application.SearchEdit;

namespace ReceiptFish.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/search-edit")]
public sealed class SearchEditController(ISearchEditService searchEditService) : ControllerBase
{
    [HttpGet("images")]
    [ProducesResponseType<IReadOnlyList<SearchImageApiResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<SearchImageApiResponse>>> SearchImages(
        [FromQuery, Range(1, long.MaxValue)] long accountId,
        [FromQuery, Range(1, long.MaxValue)] long? companyId,
        [FromQuery] string? query,
        [FromQuery, Range(1, 200)] int take = 100,
        CancellationToken cancellationToken = default)
    {
        if (!TryResolveActorId(out var actorId))
        {
            return Forbid();
        }

        try
        {
            var results = await searchEditService.SearchImagesAsync(new SearchImagesRequest(
                accountId,
                actorId,
                companyId,
                query,
                take <= 0 ? 100 : take), cancellationToken);

            return Ok(results.Select(ToApiResponse).ToList());
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    [HttpPut("images/{imageId:long}/metadata")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult> UpdateMetadata(
        long imageId,
        [FromBody] UpdateImageMetadataApiRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryResolveActorId(out var actorId))
        {
            return Forbid();
        }

        try
        {
            var updated = await searchEditService.UpdateImageMetadataAsync(new UpdateImageMetadataRequest(
                request.AccountId,
                imageId,
                actorId,
                request.Notes,
                request.MetadataJson), cancellationToken);

            if (!updated)
            {
                return NotFound(new ProblemDetails
                {
                    Title = "Image was not found.",
                    Detail = $"Image {imageId} for account {request.AccountId} was not found.",
                    Status = StatusCodes.Status404NotFound
                });
            }

            return NoContent();
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    [HttpPost("images/{imageId:long}/edit-intents")]
    [ProducesResponseType<EditedImageIntentApiResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EditedImageIntentApiResponse>> CreateEditedIntent(
        long imageId,
        [FromBody] CreateEditedImageIntentApiRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryResolveActorId(out var actorId))
        {
            return Forbid();
        }

        try
        {
            var result = await searchEditService.CreateEditedImageIntentAsync(new CreateEditedImageIntentRequest(
                request.AccountId,
                imageId,
                actorId,
                request.FileName,
                request.ContentType,
                request.FileSizeBytes,
                request.RevisionNotes), cancellationToken);

            return Ok(new EditedImageIntentApiResponse(
                result.StorageProvider,
                result.BucketName,
                result.ObjectKey,
                result.UploadUrl,
                result.ExpiresUtc,
                result.MaxFileSizeBytes,
                result.OriginalObjectKey));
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
                Title = "Image was not found.",
                Detail = ex.Message,
                Status = StatusCodes.Status404NotFound
            });
        }
    }

    [HttpPost("images/{imageId:long}/edit-finalize")]
    [ProducesResponseType<SearchImageApiResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<SearchImageApiResponse>> FinalizeEditedImage(
        long imageId,
        [FromBody] FinalizeEditedImageApiRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryResolveActorId(out var actorId))
        {
            return Forbid();
        }

        try
        {
            var result = await searchEditService.FinalizeEditedImageAsync(new FinalizeEditedImageRequest(
                request.AccountId,
                imageId,
                actorId,
                request.FileName,
                request.ContentType,
                request.FileSizeBytes,
                request.ObjectKey,
                request.RevisionNotes), cancellationToken);

            if (result is null)
            {
                return NotFound(new ProblemDetails
                {
                    Title = "Image was not found.",
                    Detail = $"Image {imageId} for account {request.AccountId} was not found.",
                    Status = StatusCodes.Status404NotFound
                });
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
    }

    private bool TryResolveActorId(out string actorId)
    {
        actorId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        return !string.IsNullOrWhiteSpace(actorId);
    }

    private static SearchImageApiResponse ToApiResponse(SearchImageSummary value)
    {
        return new SearchImageApiResponse(
            value.ImageId,
            value.AccountId,
            value.CompanyId,
            value.CompanyName,
            value.FileName,
            value.ContentType,
            value.FileSizeBytes,
            value.ObjectKey,
            value.Notes,
            value.MetadataJson,
            value.UploadedByUserId,
            value.UploadedUtc,
            value.UpdatedUtc);
    }
}

public sealed record UpdateImageMetadataApiRequest(
    [property: Range(1, long.MaxValue)] long AccountId,
    [property: Required] string Notes,
    string? MetadataJson);

public sealed record CreateEditedImageIntentApiRequest(
    [property: Range(1, long.MaxValue)] long AccountId,
    [property: Required] string FileName,
    [property: Required] string ContentType,
    [property: Range(1, 5 * 1024 * 1024)] long FileSizeBytes,
    string? RevisionNotes);

public sealed record EditedImageIntentApiResponse(
    string StorageProvider,
    string BucketName,
    string ObjectKey,
    string UploadUrl,
    DateTimeOffset ExpiresUtc,
    long MaxFileSizeBytes,
    string OriginalObjectKey);

public sealed record FinalizeEditedImageApiRequest(
    [property: Range(1, long.MaxValue)] long AccountId,
    [property: Required] string FileName,
    [property: Required] string ContentType,
    [property: Range(1, 5 * 1024 * 1024)] long FileSizeBytes,
    [property: Required] string ObjectKey,
    string? RevisionNotes);

public sealed record SearchImageApiResponse(
    long ImageId,
    long AccountId,
    long CompanyId,
    string CompanyName,
    string FileName,
    string ContentType,
    long FileSizeBytes,
    string ObjectKey,
    string Notes,
    string MetadataJson,
    string UploadedByUserId,
    DateTimeOffset UploadedUtc,
    DateTimeOffset UpdatedUtc);
