namespace ReceiptFish.Web.Infrastructure.Persistence.Entities;

public sealed class AccountantClientAccess
{
    public long AccountantClientAccessId { get; set; }
    public long AccountId { get; set; }
    public string AccountantUserId { get; set; } = string.Empty;
    public string ClientUserId { get; set; } = string.Empty;
    public DateTimeOffset CreatedUtc { get; set; }
}
