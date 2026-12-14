namespace ReceiptFish.Web.Application.SearchEdit;

public interface ISearchEditService
{
    Task<IReadOnlyList<ImageSearchResult>> SearchImagesAsync(SearchImagesRequest request, CancellationToken cancellationToken = default);
    Task<ImageSearchResult?> GetImageAsync(long accountId, long imageId, string actorId, CancellationToken cancellationToken = default);
    Task<bool> UpdateImageMetadataAsync(UpdateImageMetadataRequest request, CancellationToken cancellationToken = default);
    Task<EditedImageIntentResponse> CreateEditedImageIntentAsync(CreateEditedImageIntentRequest request, CancellationToken cancellationToken = default);
    Task<ImageSearchResult?> FinalizeEditedImageAsync(FinalizeEditedImageRequest request, CancellationToken cancellationToken = default);
}

public sealed record SearchImagesRequest(long AccountId, string ActorId, long? CompanyId, string? SearchText);

public sealed record UpdateImageMetadataRequest(long AccountId, long ImageId, string ActorId, string InputText, string MetadataJson);

public sealed record CreateEditedImageIntentRequest(
    long AccountId,
    long ImageId,
    string ActorId,
    string FileName,
    string ContentType,
    long FileSizeBytes);

public sealed record EditedImageIntentResponse(
    string StorageProvider,
    string BucketName,
    string ObjectKey,
    string UploadUrl,
    DateTimeOffset ExpiresUtc,
    long MaxFileSizeBytes);

public sealed record FinalizeEditedImageRequest(
    long AccountId,
    long ImageId,
    string ActorId,
    string FileName,
    string ContentType,
    long FileSizeBytes,
    string ObjectKey,
    string RevisionNotes);

public sealed record ImageSearchResult(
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
