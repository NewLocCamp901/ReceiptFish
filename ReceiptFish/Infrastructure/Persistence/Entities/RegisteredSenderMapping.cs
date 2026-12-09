namespace ReceiptFish.Web.Infrastructure.Persistence.Entities;

public sealed class RegisteredSenderMapping
{
    public long RegisteredSenderMappingId { get; set; }
    public long AccountId { get; set; }
    public string? SenderEmail { get; set; }
    public string? SenderPhoneNumber { get; set; }
    public long? CompanyId { get; set; }
    public string? ClientUserId { get; set; }
    public bool IsActive { get; set; }
    public DateTimeOffset CreatedUtc { get; set; }
    public DateTimeOffset UpdatedUtc { get; set; }
}
