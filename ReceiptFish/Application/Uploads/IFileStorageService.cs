namespace ReceiptFish.Web.Application.Uploads;

public interface IFileStorageService
{
    Task<CreateUploadUrlResult> CreateUploadUrlAsync(
        long accountId,
        long companyId,
        string fileName,
        string contentType,
        CancellationToken cancellationToken = default);
}

public sealed record CreateUploadUrlResult(
    string StorageProvider,
    string BucketName,
    string ObjectKey,
    string UploadUrl,
    DateTimeOffset ExpiresUtc);
