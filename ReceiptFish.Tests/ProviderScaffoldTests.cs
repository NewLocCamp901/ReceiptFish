using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using ReceiptFish.Web.Application.Providers;
using ReceiptFish.Web.Controllers;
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
            new DisabledTwilioSmsProvider(twilio));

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
            new DisabledTwilioSmsProvider(twilio));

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
            new DisabledTwilioSmsProvider(twilio));

        var result = await controller.SendTwilioSms(
            new TwilioSmsApiRequest("+15555550100", "Test", null),
            CancellationToken.None);

        Assert.Equal(503, Assert.IsType<ObjectResult>(result).StatusCode);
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
}
