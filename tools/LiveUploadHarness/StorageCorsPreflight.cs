namespace ReceiptFish.LiveUploadHarness;

public static class StorageCorsPreflight
{
    public static async Task CheckAsync(HttpClient client, Uri target, Action<string> report)
    {
        var passed = true;
        foreach (var origin in new[] { "http://localhost:5175", "https://localhost:7285" })
        {
            using var request = new HttpRequestMessage(HttpMethod.Options, target);
            request.Headers.TryAddWithoutValidation("Origin", origin);
            request.Headers.TryAddWithoutValidation("Access-Control-Request-Method", "PUT");
            request.Headers.TryAddWithoutValidation("Access-Control-Request-Headers", "content-type");
            try
            {
                using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
                var originCheck = ClassifyHeader(response, "Access-Control-Allow-Origin", values => values.Contains(origin));
                var methodCheck = ClassifyHeader(response, "Access-Control-Allow-Methods", values => ContainsToken(values, "PUT"));
                var headerCheck = ClassifyHeader(response, "Access-Control-Allow-Headers", values => ContainsToken(values, "content-type"));
                var allowed = response.IsSuccessStatusCode && originCheck == "pass" && methodCheck == "pass" && headerCheck == "pass";
                report($"CORS preflight {origin}: HTTP {(int)response.StatusCode}; success-status={response.IsSuccessStatusCode}; allow-origin={originCheck}; allow-method-PUT={methodCheck}; allow-header-content-type={headerCheck}; result={(allowed ? "pass" : "fail")}.");
                passed &= allowed;
            }
            catch (HttpRequestException ex)
            {
                report($"CORS preflight {origin}: no completed response; transport={ex.HttpRequestError}; result=fail. Details suppressed.");
                throw;
            }
            catch (OperationCanceledException)
            {
                report($"CORS preflight {origin}: no completed response; timeout-or-canceled; result=fail. Details suppressed.");
                throw;
            }
        }
        if (!passed) throw new InvalidOperationException("Storage CORS preflight failed.");
    }

    private static string ClassifyHeader(HttpResponseMessage response, string name, Func<IEnumerable<string>, bool> matches)
    {
        if (!response.Headers.TryGetValues(name, out var values)) return "missing";
        return matches(values) ? "pass" : "mismatch";
    }

    private static bool ContainsToken(IEnumerable<string> values, string expected) =>
        values.Any(value => value.Split(',').Any(token => token.Trim().Equals(expected, StringComparison.OrdinalIgnoreCase)));
}
