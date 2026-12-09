using ReceiptFish.Web.Infrastructure.Persistence.Enums;

namespace ReceiptFish.Web.Infrastructure.Persistence.Entities;

public sealed class RegistrationDraft
{
    public long RegistrationDraftId { get; set; }
    public string Email { get; set; } = string.Empty;
    public string RegistrantName { get; set; } = string.Empty;
    public string FirmName { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string BillingAddressJson { get; set; } = string.Empty;
    public string? SelectedSubscriptionPlaceholder { get; set; }
    public RegistrationDraftStatus Status { get; set; } = RegistrationDraftStatus.Draft;
    public DateTimeOffset CreatedUtc { get; set; }
    public DateTimeOffset UpdatedUtc { get; set; }

    public ICollection<SubscriptionCheckoutAttempt> SubscriptionCheckoutAttempts { get; set; } = new List<SubscriptionCheckoutAttempt>();
}
