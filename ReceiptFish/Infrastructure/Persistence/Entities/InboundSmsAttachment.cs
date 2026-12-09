namespace ReceiptFish.Web.Infrastructure.Persistence.Entities;

public sealed class InboundSmsAttachment
{
    public long InboundSmsAttachmentId { get; set; }
    public long InboundSmsMessageId { get; set; }
    public long? ImageId { get; set; }
    public string MediaUrl { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long? FileSizeBytes { get; set; }
    public DateTimeOffset CreatedUtc { get; set; }
}
