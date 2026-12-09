using ReceiptFish.Web.Infrastructure.Persistence.Enums;

namespace ReceiptFish.Web.Infrastructure.Persistence.Entities;

public sealed class SubscriptionCheckoutAttempt
{
    public long SubscriptionCheckoutAttemptId { get; set; }
    public long RegistrationDraftId { get; set; }
    public string PaymentProcessor { get; set; } = "Stripe";
    public string? ProcessorSessionId { get; set; }
    public string? ProcessorPaymentIntentId { get; set; }
    public decimal Amount { get; set; }
    public string Currency { get; set; } = "USD";
    public SubscriptionCheckoutAttemptStatus Status { get; set; } = SubscriptionCheckoutAttemptStatus.Initiated;
    public string? FailureReason { get; set; }
    public DateTimeOffset CreatedUtc { get; set; }
    public DateTimeOffset UpdatedUtc { get; set; }

    public RegistrationDraft RegistrationDraft { get; set; } = null!;
}
