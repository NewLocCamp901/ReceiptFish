namespace ReceiptFish.Web.Infrastructure.Persistence.Entities;

public sealed class UploadIntent
{
    public Guid UploadIntentId { get; set; }
    public long AccountId { get; set; }
    public long CompanyId { get; set; }
    public string ActorUserId { get; set; } = string.Empty;
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public string Notes { get; set; } = string.Empty;
    public string StorageProvider { get; set; } = string.Empty;
    public string BucketName { get; set; } = string.Empty;
    public string ObjectKey { get; set; } = string.Empty;
    public DateTimeOffset ExpiresUtc { get; set; }
    public long? CompletedImageId { get; set; }
    public Image? CompletedImage { get; set; }
}
