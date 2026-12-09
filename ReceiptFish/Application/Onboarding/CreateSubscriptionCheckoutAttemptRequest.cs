using ReceiptFish.Web.Infrastructure.Persistence.Enums;

namespace ReceiptFish.Web.Application.Onboarding;

public sealed record CreateSubscriptionCheckoutAttemptRequest(
    long RegistrationDraftId,
    string PaymentProcessor,
    string? ProcessorSessionId,
    string? ProcessorPaymentIntentId,
    decimal Amount,
    string Currency,
    SubscriptionCheckoutAttemptStatus Status,
    string? FailureReason);
