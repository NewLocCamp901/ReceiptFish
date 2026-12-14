using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using ReceiptFish.Web.Application.Providers;
using ReceiptFish.Web.Infrastructure.Providers;

namespace ReceiptFish.Web.Controllers;

[ApiController]
[Route("api/providers")]
public sealed class ProvidersController(
    IOptions<StripeProviderOptions> stripeOptions,
    IOptions<TwilioProviderOptions> twilioOptions,
    IStripeCheckoutProvider stripeProvider,
    ITwilioSmsProvider twilioProvider) : ControllerBase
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

public sealed record TwilioSmsApiRequest(
    string ToPhoneNumber,
    string Message,
    string? MediaUrl);

public sealed record TwilioSmsApiResponse(
    string MessageSid,
    string Status);
