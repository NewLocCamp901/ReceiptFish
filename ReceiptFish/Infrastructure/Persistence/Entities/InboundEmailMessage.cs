namespace ReceiptFish.Web.Infrastructure.Persistence.Entities;

public sealed class InboundEmailMessage
{
    public long InboundEmailMessageId { get; set; }
    public long? AccountId { get; set; }
    public long? ResolvedCompanyId { get; set; }
    public string? ResolvedClientUserId { get; set; }
    public string SenderEmail { get; set; } = string.Empty;
    public string Subject { get; set; } = string.Empty;
    public string BodyText { get; set; } = string.Empty;
    public string ProcessingStatus { get; set; } = string.Empty;
    public DateTimeOffset ReceivedUtc { get; set; }
    public DateTimeOffset? ProcessedUtc { get; set; }
    public string? ErrorMessage { get; set; }
}
