using Microsoft.Extensions.Options;
using ReceiptFish.Web.Application.Providers;

namespace ReceiptFish.Web.Infrastructure.Providers;

public sealed class DisabledStripeCheckoutProvider(IOptions<StripeProviderOptions> options)
    : IStripeCheckoutProvider
{
    public Task<StripeCheckoutSession?> CreateCheckoutSessionAsync(
        StripeCheckoutRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!options.Value.Enabled)
        {
            return Task.FromResult<StripeCheckoutSession?>(null);
        }

        throw new InvalidOperationException("Stripe SDK integration is not configured yet.");
    }
}

public sealed class DisabledTwilioSmsProvider(IOptions<TwilioProviderOptions> options)
    : ITwilioSmsProvider
{
    public Task<TwilioSmsResult?> SendSmsAsync(
        TwilioSmsRequest request,
        CancellationToken cancellationToken = default)
    {
        if (!options.Value.Enabled)
        {
            return Task.FromResult<TwilioSmsResult?>(null);
        }

        throw new InvalidOperationException("Twilio SDK integration is not configured yet.");
    }
}
