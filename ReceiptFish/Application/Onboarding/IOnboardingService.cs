using ReceiptFish.Web.Infrastructure.Persistence.Enums;

namespace ReceiptFish.Web.Application.Onboarding;

public interface IOnboardingService
{
    Task<long> CreateRegistrationDraftAsync(CreateRegistrationDraftRequest request, CancellationToken cancellationToken = default);
    Task<long> CreateSubscriptionCheckoutAttemptAsync(CreateSubscriptionCheckoutAttemptRequest request, CancellationToken cancellationToken = default);
    Task<RegistrationDraftSummary?> GetRegistrationDraftAsync(long registrationDraftId, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<SubscriptionCheckoutAttemptSummary>> GetSubscriptionCheckoutAttemptsAsync(long registrationDraftId, CancellationToken cancellationToken = default);
    Task<bool> MarkRegistrationDraftCheckoutPendingAsync(long registrationDraftId, CancellationToken cancellationToken = default);
    Task<OnboardingCompletionResult> ProcessCheckoutPaymentResultAsync(ProcessCheckoutPaymentResultRequest request, CancellationToken cancellationToken = default);
    Task<OnboardingCompletionResult?> ProcessCheckoutPaymentResultFromProviderAsync(ProcessCheckoutPaymentResultFromProviderRequest request, CancellationToken cancellationToken = default);
}

public sealed record RegistrationDraftSummary(
    long RegistrationDraftId,
    string Email,
    string RegistrantName,
    string FirmName,
    string? PhoneNumber,
    string BillingAddressJson,
    string? SelectedSubscriptionPlaceholder,
    RegistrationDraftStatus Status,
    DateTimeOffset CreatedUtc,
    DateTimeOffset UpdatedUtc);

public sealed record SubscriptionCheckoutAttemptSummary(
    long SubscriptionCheckoutAttemptId,
    long RegistrationDraftId,
    string PaymentProcessor,
    string? ProcessorSessionId,
    string? ProcessorPaymentIntentId,
    decimal Amount,
    string Currency,
    SubscriptionCheckoutAttemptStatus Status,
    string? FailureReason,
    DateTimeOffset CreatedUtc,
    DateTimeOffset UpdatedUtc);

public sealed record ProcessCheckoutPaymentResultRequest(
    long SubscriptionCheckoutAttemptId,
    string ActorId,
    SubscriptionCheckoutAttemptStatus PaymentStatus,
    string? FailureReason);

public sealed record ProcessCheckoutPaymentResultFromProviderRequest(
    string PaymentProcessor,
    string? ProcessorSessionId,
    string? ProcessorPaymentIntentId,
    SubscriptionCheckoutAttemptStatus PaymentStatus,
    string? FailureReason);

public sealed record OnboardingCompletionResult(
    long SubscriptionCheckoutAttemptId,
    long RegistrationDraftId,
    SubscriptionCheckoutAttemptStatus CheckoutStatus,
    RegistrationDraftStatus RegistrationDraftStatus,
    long? AccountId,
    string? AdminUserId,
    long? CompanyId,
    bool IsIdempotentReplay);
