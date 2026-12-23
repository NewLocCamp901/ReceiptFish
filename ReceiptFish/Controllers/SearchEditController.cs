using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ReceiptFish.Web.Application.SearchEdit;
using ReceiptFish.Web.Application.Uploads;

namespace ReceiptFish.Web.Controllers;

[ApiController]
[Authorize]
[Route("api/search-edit")]
public sealed class SearchEditController(ISearchEditService searchEditService) : ControllerBase
{
    [HttpGet("images")]
    [ProducesResponseType<IReadOnlyList<ImageSearchApiResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<IReadOnlyList<ImageSearchApiResponse>>> SearchImages(
        [FromQuery, Range(1, long.MaxValue)] long accountId,
        [FromQuery, Range(1, long.MaxValue)] long? companyId,
        [FromQuery] string? searchText,
        CancellationToken cancellationToken)
    {
        if (!TryResolveActorId(out var actorId))
        {
            return Forbid();
        }

        try
        {
            var results = await searchEditService.SearchImagesAsync(new SearchImagesRequest(accountId, actorId, companyId, searchText), cancellationToken);
            return Ok(results.Select(ToApiResponse).ToList());
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    [HttpGet("images/{imageId:long}")]
    [ProducesResponseType<ImageSearchApiResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ImageSearchApiResponse>> GetImage(
        [FromRoute, Range(1, long.MaxValue)] long imageId,
        [FromQuery, Range(1, long.MaxValue)] long accountId,
        CancellationToken cancellationToken)
    {
        if (!TryResolveActorId(out var actorId))
        {
            return Forbid();
        }

        try
        {
            var result = await searchEditService.GetImageAsync(accountId, imageId, actorId, cancellationToken);
            if (result is null)
            {
                return NotFound();
            }

            return Ok(ToApiResponse(result));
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
        [FromRoute, Range(1, long.MaxValue)] long imageId,
        [FromBody] UpdateImageMetadataApiRequest request,
        CancellationToken cancellationToken)
    {
        if (!TryResolveActorId(out var actorId))
        {
            return Forbid();
        }

        try
        {
            var updated = await searchEditService.UpdateImageMetadataAsync(
                new UpdateImageMetadataRequest(request.AccountId, imageId, actorId, request.InputText, request.MetadataJson),
                cancellationToken);

            if (!updated)
            {
                return NotFound();
            }

            return NoContent();
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    [HttpPost("images/{imageId:long}/edited-intents")]
    [ProducesResponseType<EditedImageIntentApiResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<EditedImageIntentApiResponse>> CreateEditedIntent(
        [FromRoute, Range(1, long.MaxValue)] long imageId,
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
                request.FileSizeBytes), cancellationToken);

            return Ok(new EditedImageIntentApiResponse(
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
                Title = "Image was not found.",
                Detail = ex.Message,
                Status = StatusCodes.Status404NotFound
            });
        }
    }

    [HttpPost("images/{imageId:long}/edited-finalize")]
    [ProducesResponseType<ImageSearchApiResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ImageSearchApiResponse>> FinalizeEditedImage(
        [FromRoute, Range(1, long.MaxValue)] long imageId,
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
    }

    private bool TryResolveActorId(out string actorId)
    {
        actorId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;
        return !string.IsNullOrWhiteSpace(actorId);
    }

    private static ImageSearchApiResponse ToApiResponse(ImageSearchResult x)
    {
        return new ImageSearchApiResponse(
            x.ImageId,
            x.AccountId,
            x.CompanyId,
            x.FileName,
            x.ContentType,
            x.FileSizeBytes,
            x.StorageProvider,
            x.ObjectKey,
            x.InputText,
            x.MetadataJson,
            x.UploadedUtc,
            x.UpdatedUtc,
            x.SourceType);
    }
}

public sealed record UpdateImageMetadataApiRequest(
    [property: Range(1, long.MaxValue)] long AccountId,
    string InputText,
    string MetadataJson);

public sealed record CreateEditedImageIntentApiRequest(
    [property: Range(1, long.MaxValue)] long AccountId,
    [property: Required] string FileName,
    [property: Required] string ContentType,
    [property: Range(1, UploadsService.MaxFileSizeBytes)] long FileSizeBytes);

public sealed record EditedImageIntentApiResponse(
    string StorageProvider,
    string BucketName,
    string ObjectKey,
    string UploadUrl,
    DateTimeOffset ExpiresUtc,
    long MaxFileSizeBytes);

public sealed record FinalizeEditedImageApiRequest(
    [property: Range(1, long.MaxValue)] long AccountId,
    [property: Required] string FileName,
    [property: Required] string ContentType,
    [property: Range(1, UploadsService.MaxFileSizeBytes)] long FileSizeBytes,
    [property: Required] string ObjectKey,
    string RevisionNotes);

public sealed record ImageSearchApiResponse(
    long ImageId,
    long AccountId,
    long CompanyId,
    string FileName,
    string ContentType,
    long FileSizeBytes,
    string StorageProvider,
    string ObjectKey,
    string InputText,
    string MetadataJson,
    DateTimeOffset UploadedUtc,
    DateTimeOffset UpdatedUtc,
    string SourceType);
