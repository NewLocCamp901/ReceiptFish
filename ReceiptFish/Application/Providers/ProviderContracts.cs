namespace ReceiptFish.Web.Application.Providers;

public sealed record StripeCheckoutRequest(
    long RegistrationDraftId,
    decimal Amount,
    string Currency,
    string SuccessUrl,
    string CancelUrl);

public sealed record StripeCheckoutSession(
    string SessionId,
    string CheckoutUrl);

public interface IStripeCheckoutProvider
{
    Task<StripeCheckoutSession?> CreateCheckoutSessionAsync(
        StripeCheckoutRequest request,
        CancellationToken cancellationToken = default);
}

public sealed record TwilioSmsRequest(
    string ToPhoneNumber,
    string Message,
    string? MediaUrl = null);

public sealed record TwilioSmsResult(
    string MessageSid,
    string Status);

public interface ITwilioSmsProvider
{
    Task<TwilioSmsResult?> SendSmsAsync(
        TwilioSmsRequest request,
        CancellationToken cancellationToken = default);
}
