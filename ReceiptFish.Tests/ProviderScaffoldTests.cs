using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using ReceiptFish.Web.Application.Onboarding;
using ReceiptFish.Web.Application.Providers;
using ReceiptFish.Web.Controllers;
using ReceiptFish.Web.Infrastructure.Persistence.Enums;
using ReceiptFish.Web.Infrastructure.Providers;
using Xunit;

namespace ReceiptFish.Tests;

public sealed class ProviderScaffoldTests
{
    [Fact]
    public void Status_ReportsDisabledProvidersWithoutSecrets()
    {
        var stripe = Options.Create(new StripeProviderOptions { Enabled = false });
        var twilio = Options.Create(new TwilioProviderOptions { Enabled = false });
        var controller = new ProvidersController(
            stripe,
            twilio,
            new DisabledStripeCheckoutProvider(stripe),
            new DisabledTwilioSmsProvider(twilio),
            new FakeOnboardingService());

        var action = controller.GetStatus();
        var result = Assert.IsType<OkObjectResult>(action.Result);
        var status = Assert.IsType<ProviderStatusApiResponse>(result.Value);

        Assert.False(status.Stripe.Enabled);
        Assert.False(status.Twilio.Enabled);
    }

    [Fact]
    public async Task StripeCheckout_Returns503_WhenDisabled()
    {
        var stripe = Options.Create(new StripeProviderOptions { Enabled = false });
        var twilio = Options.Create(new TwilioProviderOptions { Enabled = false });
        var controller = new ProvidersController(
            stripe,
            twilio,
            new DisabledStripeCheckoutProvider(stripe),
            new DisabledTwilioSmsProvider(twilio),
            new FakeOnboardingService());

        var result = await controller.CreateStripeCheckoutSession(
            new StripeCheckoutApiRequest(12, 39.99m, "USD"),
            CancellationToken.None);

        Assert.Equal(503, Assert.IsType<ObjectResult>(result).StatusCode);
    }

    [Fact]
    public async Task TwilioSms_Returns503_WhenDisabled()
    {
        var stripe = Options.Create(new StripeProviderOptions { Enabled = false });
        var twilio = Options.Create(new TwilioProviderOptions { Enabled = false });
        var controller = new ProvidersController(
            stripe,
            twilio,
            new DisabledStripeCheckoutProvider(stripe),
            new DisabledTwilioSmsProvider(twilio),
            new FakeOnboardingService());

        var result = await controller.SendTwilioSms(
            new TwilioSmsApiRequest("+15555550100", "Test", null),
            CancellationToken.None);

        Assert.Equal(503, Assert.IsType<ObjectResult>(result).StatusCode);
    }

    [Fact]
    public async Task StripeWebhook_ReturnsBadRequest_WhenSignatureHeaderMissing()
    {
        var stripe = Options.Create(new StripeProviderOptions
        {
            Enabled = true,
            WebhookSecret = "whsec_test"
        });

        var onboarding = new FakeOnboardingService();
        var controller = CreateController(stripe, onboarding);
        controller.ControllerContext.HttpContext.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes("{}"));

        var result = await controller.HandleStripeWebhook(CancellationToken.None);

        var badRequest = Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Equal(StatusCodes.Status400BadRequest, badRequest.StatusCode);
    }

    [Fact]
    public async Task StripeWebhook_ProcessesCheckoutCompletedEvent_WhenSignatureIsValid()
    {
        var webhookSecret = "whsec_test";
        var stripe = Options.Create(new StripeProviderOptions
        {
            Enabled = true,
            WebhookSecret = webhookSecret
        });

        var onboarding = new FakeOnboardingService();
        var controller = CreateController(stripe, onboarding);

        var payload = "{\"id\":\"evt_test_1\",\"object\":\"event\",\"type\":\"checkout.session.completed\",\"data\":{\"object\":{\"id\":\"cs_test_123\",\"object\":\"checkout.session\",\"payment_intent\":\"pi_test_123\"}}}";
        var signature = BuildStripeSignatureHeader(payload, webhookSecret);

        controller.ControllerContext.HttpContext.Request.Body = new MemoryStream(Encoding.UTF8.GetBytes(payload));
        controller.ControllerContext.HttpContext.Request.Headers["Stripe-Signature"] = signature;

        var result = await controller.HandleStripeWebhook(CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<StripeWebhookApiResponse>(ok.Value);

        Assert.True(response.IsHandled);
        Assert.True(response.WasProcessed);
        Assert.Equal(SubscriptionCheckoutAttemptStatus.Succeeded, onboarding.LastProviderRequest?.PaymentStatus);
        Assert.Equal("cs_test_123", onboarding.LastProviderRequest?.ProcessorSessionId);
        Assert.Equal("pi_test_123", onboarding.LastProviderRequest?.ProcessorPaymentIntentId);
    }

    [Fact]
    public async Task DisabledProviders_DoNotReturnLiveResults()
    {
        var stripe = Options.Create(new StripeProviderOptions { Enabled = false });
        var twilio = Options.Create(new TwilioProviderOptions { Enabled = false });

        var stripeSession = await new DisabledStripeCheckoutProvider(stripe)
            .CreateCheckoutSessionAsync(new StripeCheckoutRequest(1, 39.99m, "USD", "/ok", "/cancel"));
        var sms = await new DisabledTwilioSmsProvider(twilio)
            .SendSmsAsync(new TwilioSmsRequest("+15555550100", "Test"));

        Assert.Null(stripeSession);
        Assert.Null(sms);
    }

    private static ProvidersController CreateController(IOptions<StripeProviderOptions> stripeOptions, FakeOnboardingService onboarding)
    {
        var twilio = Options.Create(new TwilioProviderOptions { Enabled = false });
        var controller = new ProvidersController(
            stripeOptions,
            twilio,
            new DisabledStripeCheckoutProvider(stripeOptions),
            new DisabledTwilioSmsProvider(twilio),
            onboarding)
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext()
            }
        };

        return controller;
    }

    private static string BuildStripeSignatureHeader(string payload, string webhookSecret)
    {
        var timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var signedPayload = $"{timestamp}.{payload}";
        var keyBytes = Encoding.UTF8.GetBytes(webhookSecret);
        var payloadBytes = Encoding.UTF8.GetBytes(signedPayload);

        using var hmac = new HMACSHA256(keyBytes);
        var hash = hmac.ComputeHash(payloadBytes);
        var signature = Convert.ToHexString(hash).ToLowerInvariant();

        return $"t={timestamp},v1={signature}";
    }

    private sealed class FakeOnboardingService : IOnboardingService
    {
        public ProcessCheckoutPaymentResultFromProviderRequest? LastProviderRequest { get; private set; }

        public Task<long> CreateRegistrationDraftAsync(CreateRegistrationDraftRequest request, CancellationToken cancellationToken = default)
            => Task.FromResult(1L);

        public Task<long> CreateSubscriptionCheckoutAttemptAsync(CreateSubscriptionCheckoutAttemptRequest request, CancellationToken cancellationToken = default)
            => Task.FromResult(1L);

        public Task<RegistrationDraftSummary?> GetRegistrationDraftAsync(long registrationDraftId, CancellationToken cancellationToken = default)
            => Task.FromResult<RegistrationDraftSummary?>(null);

        public Task<IReadOnlyList<SubscriptionCheckoutAttemptSummary>> GetSubscriptionCheckoutAttemptsAsync(long registrationDraftId, CancellationToken cancellationToken = default)
            => Task.FromResult<IReadOnlyList<SubscriptionCheckoutAttemptSummary>>(Array.Empty<SubscriptionCheckoutAttemptSummary>());

        public Task<bool> MarkRegistrationDraftCheckoutPendingAsync(long registrationDraftId, CancellationToken cancellationToken = default)
            => Task.FromResult(false);

        public Task<OnboardingCompletionResult> ProcessCheckoutPaymentResultAsync(ProcessCheckoutPaymentResultRequest request, CancellationToken cancellationToken = default)
            => Task.FromResult(new OnboardingCompletionResult(
                1,
                1,
                SubscriptionCheckoutAttemptStatus.Succeeded,
                RegistrationDraftStatus.Completed,
                1,
                "user-1",
                1,
                false));

        public Task<OnboardingCompletionResult?> ProcessCheckoutPaymentResultFromProviderAsync(ProcessCheckoutPaymentResultFromProviderRequest request, CancellationToken cancellationToken = default)
        {
            LastProviderRequest = request;
            return Task.FromResult<OnboardingCompletionResult?>(new OnboardingCompletionResult(
                1,
                1,
                request.PaymentStatus,
                request.PaymentStatus == SubscriptionCheckoutAttemptStatus.Succeeded
                    ? RegistrationDraftStatus.Completed
                    : RegistrationDraftStatus.CheckoutPending,
                request.PaymentStatus == SubscriptionCheckoutAttemptStatus.Succeeded ? 1001 : null,
                request.PaymentStatus == SubscriptionCheckoutAttemptStatus.Succeeded ? "user-123" : null,
                request.PaymentStatus == SubscriptionCheckoutAttemptStatus.Succeeded ? 2002 : null,
                false));
        }
    }
}
