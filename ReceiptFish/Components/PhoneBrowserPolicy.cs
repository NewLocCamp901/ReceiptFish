namespace ReceiptFish.Web.Components;

public static class PhoneBrowserPolicy
{
    public static bool IsPhoneBrowser(string? userAgent, bool? mobileHint)
    {
        if (mobileHint.HasValue)
        {
            return mobileHint.Value;
        }

        if (string.IsNullOrWhiteSpace(userAgent))
        {
            return false;
        }

        return userAgent.Contains("iPhone", StringComparison.OrdinalIgnoreCase)
            || userAgent.Contains("iPod", StringComparison.OrdinalIgnoreCase)
            || (userAgent.Contains("Android", StringComparison.OrdinalIgnoreCase)
                && userAgent.Contains("Mobile", StringComparison.OrdinalIgnoreCase));
    }
}
