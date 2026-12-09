namespace ReceiptFish.Web.Infrastructure.Persistence.Entities;

public sealed class InboundSmsMessage
{
    public long InboundSmsMessageId { get; set; }
    public long? AccountId { get; set; }
    public long? ResolvedCompanyId { get; set; }
    public string? ResolvedClientUserId { get; set; }
    public string SenderPhoneNumber { get; set; } = string.Empty;
    public string MessageBody { get; set; } = string.Empty;
    public int MediaCount { get; set; }
    public string ProcessingStatus { get; set; } = string.Empty;
    public DateTimeOffset ReceivedUtc { get; set; }
    public DateTimeOffset? ProcessedUtc { get; set; }
    public string? ErrorMessage { get; set; }
}
