using System.Net;
using ReceiptFish.LiveUploadHarness;
using Xunit;

namespace ReceiptFish.LiveUploadHarness.Tests;

public sealed class StorageCorsPreflightTests
{
    private static readonly Uri Target = new("https://storage.invalid/private-bucket/object?X-Amz-Signature=secret-marker");

    [Theory]
    [InlineData(200)]
    [InlineData(204)]
    [InlineData(299)]
    public async Task CheckAsync_PreservesRequestShapeAndAcceptsBothOrigins(int status)
    {
        var origins = new List<string>();
        var contents = new List<UnreadableContent>();
        using var client = new HttpClient(new StubHandler(request =>
        {
            Assert.Equal(HttpMethod.Options, request.Method);
            Assert.Equal(Target, request.RequestUri);
            Assert.Null(request.Content);
            Assert.Equal("PUT", Assert.Single(request.Headers.GetValues("Access-Control-Request-Method")));
            Assert.Equal("content-type", Assert.Single(request.Headers.GetValues("Access-Control-Request-Headers")));
            var origin = Assert.Single(request.Headers.GetValues("Origin"));
            origins.Add(origin);
            var response = Allowed(origin);
            response.StatusCode = (HttpStatusCode)status;
            var content = new UnreadableContent();
            contents.Add(content);
            response.Content = content;
            return response;
        }));
        var output = new List<string>();

        await StorageCorsPreflight.CheckAsync(client, Target, output.Add);

        Assert.Equal(new[] { "http://localhost:5175", "https://localhost:7285" }, origins);
        Assert.Equal(2, output.Count);
        Assert.All(output, line =>
        {
            Assert.Contains($"HTTP {status}", line);
            Assert.Contains("allow-origin=pass; allow-method-PUT=pass; allow-header-content-type=pass; result=pass", line);
        });
        Assert.All(contents, content =>
        {
            Assert.False(content.ReadAttempted);
            Assert.True(content.Disposed);
        });
    }

    [Theory]
    [InlineData("missing-origin", "allow-origin=missing")]
    [InlineData("wrong-origin", "allow-origin=mismatch")]
    [InlineData("wildcard-origin", "allow-origin=mismatch")]
    [InlineData("missing-method", "allow-method-PUT=missing")]
    [InlineData("wrong-method", "allow-method-PUT=mismatch")]
    [InlineData("wildcard-method", "allow-method-PUT=mismatch")]
    [InlineData("missing-header", "allow-header-content-type=missing")]
    [InlineData("wrong-header", "allow-header-content-type=mismatch")]
    [InlineData("wildcard-header", "allow-header-content-type=mismatch")]
    [InlineData("non-success", "HTTP 403; success-status=False")]
    public async Task CheckAsync_ReportsFailedRequirementAndStillChecksSecondOrigin(string failure, string expected)
    {
        var calls = 0;
        using var client = new HttpClient(new StubHandler(request =>
        {
            var response = Allowed(Assert.Single(request.Headers.GetValues("Origin")));
            if (++calls != 1) return response;
            switch (failure)
            {
                case "missing-origin": response.Headers.Remove("Access-Control-Allow-Origin"); break;
                case "wrong-origin": ReplaceHeader(response, "Access-Control-Allow-Origin", "provider-secret"); break;
                case "wildcard-origin": ReplaceHeader(response, "Access-Control-Allow-Origin", "*"); break;
                case "missing-method": response.Headers.Remove("Access-Control-Allow-Methods"); break;
                case "wrong-method": ReplaceHeader(response, "Access-Control-Allow-Methods", "GET"); break;
                case "wildcard-method": ReplaceHeader(response, "Access-Control-Allow-Methods", "*"); break;
                case "missing-header": response.Headers.Remove("Access-Control-Allow-Headers"); break;
                case "wrong-header": ReplaceHeader(response, "Access-Control-Allow-Headers", "x-other"); break;
                case "wildcard-header": ReplaceHeader(response, "Access-Control-Allow-Headers", "*"); break;
                case "non-success": response.StatusCode = HttpStatusCode.Forbidden; break;
            }
            return response;
        }));
        var output = new List<string>();

        await Assert.ThrowsAsync<InvalidOperationException>(() => StorageCorsPreflight.CheckAsync(client, Target, output.Add));

        Assert.Equal(2, calls);
        Assert.Contains(expected, output[0]);
        Assert.Contains("http://localhost:5175", output[0]);
        Assert.Contains("result=fail", output[0]);
        Assert.Contains("https://localhost:7285", output[1]);
        Assert.Contains("result=pass", output[1]);
        AssertRedacted(output);
    }

    [Fact]
    public async Task CheckAsync_RejectsSecondOriginFailure()
    {
        using var client = new HttpClient(new StubHandler(request =>
        {
            var origin = Assert.Single(request.Headers.GetValues("Origin"));
            return Allowed(origin == "https://localhost:7285" ? "http://localhost:5175" : origin);
        }));
        var output = new List<string>();

        await Assert.ThrowsAsync<InvalidOperationException>(() => StorageCorsPreflight.CheckAsync(client, Target, output.Add));

        Assert.Contains("result=pass", output[0]);
        Assert.Contains("allow-origin=mismatch", output[1]);
        Assert.Contains("result=fail", output[1]);
    }

    [Fact]
    public async Task CheckAsync_DoesNotLogProviderValuesOrReadResponseBody()
    {
        var contents = new List<UnreadableContent>();
        using var client = new HttpClient(new StubHandler(_ =>
        {
            var content = new UnreadableContent();
            contents.Add(content);
            var response = new HttpResponseMessage(HttpStatusCode.Forbidden)
            {
                ReasonPhrase = "provider-secret",
                Content = content
            };
            response.Headers.TryAddWithoutValidation("Access-Control-Allow-Origin", Target.ToString());
            response.Headers.TryAddWithoutValidation("Access-Control-Allow-Methods", "provider-secret");
            response.Headers.TryAddWithoutValidation("Access-Control-Allow-Headers", "secret-marker");
            response.Headers.TryAddWithoutValidation("Location", Target.ToString());
            return response;
        }));
        var output = new List<string>();

        await Assert.ThrowsAsync<InvalidOperationException>(() => StorageCorsPreflight.CheckAsync(client, Target, output.Add));

        Assert.Equal(2, output.Count);
        AssertRedacted(output);
        Assert.All(contents, content =>
        {
            Assert.False(content.ReadAttempted);
            Assert.True(content.Disposed);
        });
    }

    [Fact]
    public async Task CheckAsync_ReportsTransportCategoryWithoutExceptionMessage()
    {
        using var client = new HttpClient(new StubHandler(_ =>
            throw new HttpRequestException(HttpRequestError.ConnectionError, $"provider-secret {Target}")));
        var output = new List<string>();

        await Assert.ThrowsAsync<HttpRequestException>(() => StorageCorsPreflight.CheckAsync(client, Target, output.Add));

        Assert.Contains("transport=ConnectionError; result=fail", Assert.Single(output));
        AssertRedacted(output);
    }

    [Fact]
    public async Task CheckAsync_ReportsCancellationWithoutExceptionMessage()
    {
        using var client = new HttpClient(new StubHandler(_ => throw new TaskCanceledException($"provider-secret {Target}")));
        var output = new List<string>();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => StorageCorsPreflight.CheckAsync(client, Target, output.Add));

        Assert.Contains("timeout-or-canceled; result=fail", Assert.Single(output));
        AssertRedacted(output);
    }

    private static HttpResponseMessage Allowed(string origin)
    {
        var response = new HttpResponseMessage(HttpStatusCode.NoContent);
        response.Headers.TryAddWithoutValidation("Access-Control-Allow-Origin", origin);
        response.Headers.TryAddWithoutValidation("Access-Control-Allow-Methods", "GET, put");
        response.Headers.TryAddWithoutValidation("Access-Control-Allow-Headers", "x-other, Content-Type");
        return response;
    }

    private static void ReplaceHeader(HttpResponseMessage response, string name, string value)
    {
        response.Headers.Remove(name);
        response.Headers.TryAddWithoutValidation(name, value);
    }

    private static void AssertRedacted(IEnumerable<string> output)
    {
        var text = string.Join("\n", output);
        foreach (var value in new[] { "storage.invalid", "private-bucket", "X-Amz-Signature", "secret-marker", "provider-secret" })
            Assert.DoesNotContain(value, text);
    }

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> respond) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(respond(request));
    }

    private sealed class UnreadableContent : HttpContent
    {
        public bool ReadAttempted { get; private set; }
        public bool Disposed { get; private set; }

        protected override Task SerializeToStreamAsync(Stream stream, TransportContext? context)
        {
            ReadAttempted = true;
            throw new InvalidOperationException("provider-secret response body must not be read");
        }

        protected override bool TryComputeLength(out long length)
        {
            length = 0;
            return false;
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing) Disposed = true;
            base.Dispose(disposing);
        }
    }
}
