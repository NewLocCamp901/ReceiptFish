using ReceiptFish.Web.Infrastructure.Persistence.Enums;

namespace ReceiptFish.Web.Infrastructure.Persistence.Entities;

public sealed class Image
{
    public long ImageId { get; set; }
    public long AccountId { get; set; }
    public long CompanyId { get; set; }
    public string UploadedByUserId { get; set; } = string.Empty;
    public ImageSourceType SourceType { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public string StorageProvider { get; set; } = "BackblazeB2";
    public string ObjectKey { get; set; } = string.Empty;
    public string BucketName { get; set; } = string.Empty;
    public string? StorageVersionId { get; set; }
    public string InputText { get; set; } = string.Empty;
    public string MetadataJson { get; set; } = string.Empty;
    public DateTimeOffset UploadedUtc { get; set; }
    public DateTimeOffset CreatedUtc { get; set; }
    public DateTimeOffset UpdatedUtc { get; set; }
}
