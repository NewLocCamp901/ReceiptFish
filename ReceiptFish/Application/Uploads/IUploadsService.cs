namespace ReceiptFish.Web.Application.Uploads;

public interface IUploadsService
{
    Task<UploadIntentResponse> CreateUploadIntentAsync(CreateUploadIntentRequest request, CancellationToken cancellationToken = default);
    Task<UploadSummary?> FinalizeUploadAsync(FinalizeUploadRequest request, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<UploadSummary>> ListRecentUploadsAsync(long accountId, long? companyId, string actorId, CancellationToken cancellationToken = default);
}

public sealed record CreateUploadIntentRequest(
    long AccountId,
    long CompanyId,
    string ActorId,
    string FileName,
    string ContentType,
    long FileSizeBytes,
    string? Notes);

public sealed record UploadIntentResponse(
    string StorageProvider,
    string BucketName,
    string ObjectKey,
    string UploadUrl,
    DateTimeOffset ExpiresUtc,
    long MaxFileSizeBytes);

public sealed record FinalizeUploadRequest(
    long AccountId,
    long CompanyId,
    string ActorId,
    string FileName,
    string ContentType,
    long FileSizeBytes,
    string ObjectKey,
    string? Notes);

public sealed record UploadSummary(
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
