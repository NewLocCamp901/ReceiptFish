using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using ReceiptFish.Web.Application.Onboarding;
using ReceiptFish.Web.Application.Providers;
using ReceiptFish.Web.Infrastructure.Persistence.Enums;
using ReceiptFish.Web.Infrastructure.Providers;
using Stripe;
using Stripe.Checkout;

namespace ReceiptFish.Web.Controllers;

[ApiController]
[Route("api/providers")]
public sealed class ProvidersController(
    IOptions<StripeProviderOptions> stripeOptions,
    IOptions<TwilioProviderOptions> twilioOptions,
    IStripeCheckoutProvider stripeProvider,
    ITwilioSmsProvider twilioProvider,
    IOnboardingService onboardingService) : ControllerBase
{
    [AllowAnonymous]
    [HttpGet("status")]
    [ProducesResponseType<ProviderStatusApiResponse>(StatusCodes.Status200OK)]
    public ActionResult<ProviderStatusApiResponse> GetStatus()
    {
        return Ok(new ProviderStatusApiResponse(
            new StripeStatusApiResponse(stripeOptions.Value.Enabled),
            new TwilioStatusApiResponse(twilioOptions.Value.Enabled)));
    }

    [AllowAnonymous]
    [HttpPost("stripe/webhook")]
    [ProducesResponseType<StripeWebhookApiResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<StripeWebhookApiResponse>> HandleStripeWebhook(CancellationToken cancellationToken)
    {
        var signature = Request.Headers["Stripe-Signature"].ToString();
        if (string.IsNullOrWhiteSpace(signature))
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Stripe signature header is missing.",
                Status = StatusCodes.Status400BadRequest
            });
        }

        var webhookSecret = stripeOptions.Value.WebhookSecret;
        if (string.IsNullOrWhiteSpace(webhookSecret))
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Stripe webhook secret is not configured.",
                Status = StatusCodes.Status400BadRequest
            });
        }

        string payload;
        using (var reader = new StreamReader(Request.Body))
        {
            payload = await reader.ReadToEndAsync(cancellationToken);
        }

        Event stripeEvent;
        try
        {
            stripeEvent = EventUtility.ConstructEvent(
                payload,
                signature,
                webhookSecret,
                throwOnApiVersionMismatch: false);
        }
        catch (StripeException ex)
        {
            return BadRequest(new ProblemDetails
            {
                Title = "Stripe webhook signature validation failed.",
                Detail = ex.Message,
                Status = StatusCodes.Status400BadRequest
            });
        }

        if (!TryMapStripeWebhookEvent(
                stripeEvent.Type,
                out var mappedStatus,
                out var failureReason,
                out var isHandled))
        {
            return Ok(new StripeWebhookApiResponse(stripeEvent.Type ?? string.Empty, false, false));
        }

        if (!isHandled || stripeEvent.Data.Object is not Session session || string.IsNullOrWhiteSpace(session.Id))
        {
            return Ok(new StripeWebhookApiResponse(stripeEvent.Type ?? string.Empty, true, false));
        }

        var completionResult = await onboardingService.ProcessCheckoutPaymentResultFromProviderAsync(
            new ProcessCheckoutPaymentResultFromProviderRequest(
                "Stripe",
                session.Id,
                session.PaymentIntentId,
                mappedStatus,
                failureReason),
            cancellationToken);

        return Ok(new StripeWebhookApiResponse(
            stripeEvent.Type ?? string.Empty,
            true,
            completionResult is not null));
    }

    [Authorize(Policy = "AccountantOnly")]
    [HttpPost("stripe/checkout-sessions")]
    [ProducesResponseType<StripeCheckoutSessionApiResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult> CreateStripeCheckoutSession(
        [FromBody] StripeCheckoutApiRequest request,
        CancellationToken cancellationToken)
    {
        if (!stripeOptions.Value.Enabled)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new ProblemDetails
                {
                    Title = "Stripe is not configured.",
                    Status = StatusCodes.Status503ServiceUnavailable
                });
        }

        var session = await stripeProvider.CreateCheckoutSessionAsync(new StripeCheckoutRequest(
            request.RegistrationDraftId,
            request.Amount,
            request.Currency,
            stripeOptions.Value.SuccessUrl,
            stripeOptions.Value.CancelUrl), cancellationToken);

        if (session is null)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        return Ok(new StripeCheckoutSessionApiResponse(session.SessionId, session.CheckoutUrl));
    }

    [Authorize]
    [HttpPost("twilio/sms")]
    [ProducesResponseType<TwilioSmsApiResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<ActionResult> SendTwilioSms(
        [FromBody] TwilioSmsApiRequest request,
        CancellationToken cancellationToken)
    {
        if (!twilioOptions.Value.Enabled)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable,
                new ProblemDetails
                {
                    Title = "Twilio is not configured.",
                    Status = StatusCodes.Status503ServiceUnavailable
                });
        }

        var result = await twilioProvider.SendSmsAsync(new TwilioSmsRequest(
            request.ToPhoneNumber,
            request.Message,
            request.MediaUrl), cancellationToken);

        if (result is null)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable);
        }

        return Ok(new TwilioSmsApiResponse(result.MessageSid, result.Status));
    }

    private static bool TryMapStripeWebhookEvent(
        string? eventType,
        out SubscriptionCheckoutAttemptStatus status,
        out string? failureReason,
        out bool isHandled)
    {
        status = SubscriptionCheckoutAttemptStatus.Initiated;
        failureReason = null;
        isHandled = false;

        switch (eventType)
        {
            case "checkout.session.completed":
            case "checkout.session.async_payment_succeeded":
                status = SubscriptionCheckoutAttemptStatus.Succeeded;
                isHandled = true;
                return true;

            case "checkout.session.async_payment_failed":
                status = SubscriptionCheckoutAttemptStatus.Failed;
                failureReason = "Stripe reported asynchronous payment failure.";
                isHandled = true;
                return true;

            case "checkout.session.expired":
                status = SubscriptionCheckoutAttemptStatus.Canceled;
                failureReason = "Stripe checkout session expired.";
                isHandled = true;
                return true;

            default:
                return false;
        }
    }
}

public sealed record ProviderStatusApiResponse(
    StripeStatusApiResponse Stripe,
    TwilioStatusApiResponse Twilio);

public sealed record StripeStatusApiResponse(bool Enabled);
public sealed record TwilioStatusApiResponse(bool Enabled);

public sealed record StripeCheckoutApiRequest(
    long RegistrationDraftId,
    decimal Amount,
    string Currency);

public sealed record StripeCheckoutSessionApiResponse(
    string SessionId,
    string CheckoutUrl);

public sealed record StripeWebhookApiResponse(
    string EventType,
    bool IsHandled,
    bool WasProcessed);

public sealed record TwilioSmsApiRequest(
    string ToPhoneNumber,
    string Message,
    string? MediaUrl);

public sealed record TwilioSmsApiResponse(
    string MessageSid,
    string Status);
