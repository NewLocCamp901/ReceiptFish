namespace ReceiptFish.Web.Infrastructure.Providers;

public sealed class StripeProviderOptions
{
    public const string SectionName = "Stripe";

    public bool Enabled { get; set; }
    public string? PublishableKey { get; set; }
    public string? SecretKey { get; set; }
    public string? WebhookSecret { get; set; }
    public string SuccessUrl { get; set; } = "/checkout/complete";
    public string CancelUrl { get; set; } = "/checkout";
}

public sealed class TwilioProviderOptions
{
    public const string SectionName = "Twilio";

    public bool Enabled { get; set; }
    public string? AccountSid { get; set; }
    public string? AuthToken { get; set; }
    public string? SmsFromNumber { get; set; }
}
