using ReceiptFish.Web.Application.Uploads;

namespace ReceiptFish.Web.Infrastructure.Storage;

public sealed class LocalFileStorageService : IFileStorageService
{
    public Task<CreateUploadUrlResult> CreateUploadUrlAsync(
        long accountId,
        long companyId,
        string fileName,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var extension = Path.GetExtension(fileName).TrimStart('.').ToLowerInvariant();
        var objectKey = $"accounts/{accountId}/companies/{companyId}/web/{Guid.NewGuid():N}{(extension.Length > 0 ? $".{extension}" : string.Empty)}";
        var expiresUtc = DateTimeOffset.UtcNow.AddMinutes(15);

        return Task.FromResult(new CreateUploadUrlResult(
            "Local",
            "receipt-fish-local",
            objectKey,
            $"/api/uploads/content?objectKey={Uri.EscapeDataString(objectKey)}",
            expiresUtc));
    }
}
