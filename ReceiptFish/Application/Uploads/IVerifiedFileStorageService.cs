namespace ReceiptFish.Web.Application.Uploads;

public interface IVerifiedFileStorageService : IFileStorageService
{
    Task<StoredObjectInfo?> GetStoredObjectAsync(string objectKey, CancellationToken cancellationToken = default);
}

public sealed record StoredObjectInfo(
    string StorageProvider,
    string BucketName,
    string ObjectKey,
    string VersionId,
    long FileSizeBytes,
    string ContentType);
