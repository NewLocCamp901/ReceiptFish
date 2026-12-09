namespace ReceiptFish.Web.Infrastructure.Persistence.Entities;

public sealed class Account
{
    public long AccountId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string FirmName { get; set; } = string.Empty;
    public string SubscriptionStatus { get; set; } = string.Empty;
    public string? StripeCustomerId { get; set; }
    public DateTimeOffset CreatedUtc { get; set; }
    public DateTimeOffset UpdatedUtc { get; set; }

    public ICollection<Company> Companies { get; set; } = new List<Company>();
}
