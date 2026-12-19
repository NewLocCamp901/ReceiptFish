namespace ReceiptFish.Web.Infrastructure.Storage;

public sealed class BackblazeStorageOptions
{
    public const string SectionName = "Backblaze";

    public string ServiceUrl { get; set; } = string.Empty;
    public string Region { get; set; } = string.Empty;
    public string BucketName { get; set; } = string.Empty;
    public string ApplicationKeyId { get; set; } = string.Empty;
    public string ApplicationKey { get; set; } = string.Empty;
}
