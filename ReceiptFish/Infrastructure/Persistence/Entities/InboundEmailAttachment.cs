namespace ReceiptFish.Web.Infrastructure.Persistence.Entities;

public sealed class InboundEmailAttachment
{
    public long InboundEmailAttachmentId { get; set; }
    public long InboundEmailMessageId { get; set; }
    public long? ImageId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSizeBytes { get; set; }
    public DateTimeOffset CreatedUtc { get; set; }
}
