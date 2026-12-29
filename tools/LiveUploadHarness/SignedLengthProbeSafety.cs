using System.Text.RegularExpressions;
using Amazon.S3.Model;

namespace ReceiptFish.LiveUploadHarness;

public static class SignedLengthProbeSafety
{
    public static string DescribePlaywrightFailure(string message)
    {
        var networkError = Regex.Match(message, @"\bnet::ERR_[A-Z0-9_]+\b", RegexOptions.CultureInvariant);
        if (networkError.Success) return $"PlaywrightException, {networkError.Value}";
        if (message.Contains("Failed to fetch", StringComparison.OrdinalIgnoreCase))
            return "PlaywrightException, browser fetch rejected";
        return "PlaywrightException";
    }

    public static string? SelectVersion(ListVersionsResponse response, string key)
    {
        if (string.IsNullOrWhiteSpace(key) || response.IsTruncated == true)
        {
            throw new InvalidOperationException("The version listing is incomplete or the test key is missing.");
        }

        var versions = (response.Versions ?? []).Where(version => version.Key == key).ToList();
        if (versions.Count == 0)
        {
            return null;
        }

        if (versions.Count != 1 || versions[0].IsDeleteMarker == true ||
            string.IsNullOrWhiteSpace(versions[0].VersionId) || versions[0].VersionId == "null")
        {
            throw new InvalidOperationException("The test object's version is ambiguous.");
        }

        return versions[0].VersionId;
    }
}
