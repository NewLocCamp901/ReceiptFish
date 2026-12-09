namespace ReceiptFish.Web.Application.SearchEdit;

public interface ISearchEditService
{
    Task<IReadOnlyList<SearchImageSummary>> SearchImagesAsync(SearchImagesRequest request, CancellationToken cancellationToken = default);
    Task<bool> UpdateImageMetadataAsync(UpdateImageMetadataRequest request, CancellationToken cancellationToken = default);
    Task<EditedImageIntentResponse> CreateEditedImageIntentAsync(CreateEditedImageIntentRequest request, CancellationToken cancellationToken = default);
    Task<SearchImageSummary?> FinalizeEditedImageAsync(FinalizeEditedImageRequest request, CancellationToken cancellationToken = default);
}

public sealed record SearchImagesRequest(
    long AccountId,
    string ActorId,
    long? CompanyId,
    string? Query,
    int Take = 100);

public sealed record UpdateImageMetadataRequest(
    long AccountId,
    long ImageId,
    string ActorId,
    string Notes,
    string? MetadataJson);

public sealed record CreateEditedImageIntentRequest(
    long AccountId,
    long ImageId,
    string ActorId,
    string FileName,
    string ContentType,
    long FileSizeBytes,
    string? RevisionNotes);

public sealed record EditedImageIntentResponse(
    string StorageProvider,
    string BucketName,
    string ObjectKey,
    string UploadUrl,
    DateTimeOffset ExpiresUtc,
    long MaxFileSizeBytes,
    string OriginalObjectKey);

public sealed record FinalizeEditedImageRequest(
    long AccountId,
    long ImageId,
    string ActorId,
    string FileName,
    string ContentType,
    long FileSizeBytes,
    string ObjectKey,
    string? RevisionNotes);

public sealed record SearchImageSummary(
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
