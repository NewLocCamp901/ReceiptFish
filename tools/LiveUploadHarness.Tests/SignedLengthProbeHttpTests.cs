using System.Net;
using ReceiptFish.LiveUploadHarness;
using Xunit;

namespace ReceiptFish.LiveUploadHarness.Tests;

public sealed class SignedLengthProbeHttpTests
{
    private const string RunId = "0123456789abcdef0123456789abcdef";
    private const string Url = "https://example.test/key?X-Amz-SignedHeaders=content-length%3Bhost";

    [Theory]
    [InlineData(1)]
    [InlineData(2)]
    public async Task NegativeProbe_SendsTheExactMismatchedBytesAndReadsOnlyKnownCode(int index)
    {
        var item = SignedLengthProbe.CreateObjects(RunId)[index];
        var handler = new CaptureHandler("<Error><Code>SignatureDoesNotMatch</Code></Error>");
        using var client = new HttpClient(handler);

        var result = await SignedLengthProbe.UploadMismatchedAsync(client, Url, RunId, item);

        Assert.Equal(403, result.Status);
        Assert.Equal("SignatureDoesNotMatch", result.Code);
        Assert.Equal(HttpMethod.Put, handler.Method);
        Assert.Equal(item.Size, handler.Length);
        Assert.Equal("application/octet-stream", handler.ContentType);
        Assert.Equal(SignedLengthProbe.TestBytes(RunId, item), handler.Bytes);
    }

    [Fact]
    public void DescribeOutcome_OnlyIncludesAllowlistedValues()
    {
        Assert.Equal("HTTP 403, signature mismatch", SignedLengthProbe.DescribeOutcome(new(403, "SignatureDoesNotMatch")));
        Assert.Equal("HTTP 403", SignedLengthProbe.DescribeOutcome(new(403, "sensitive provider data")));
        Assert.Equal("unknown HTTP status", SignedLengthProbe.DescribeOutcome(new(-1, null)));
    }

    [Theory]
    [InlineData("<Error><Code>AccessDenied</Code></Error>")]
    [InlineData("not-xml")]
    [InlineData("<!DOCTYPE x [<!ENTITY a 'test'>]><Error><Code>&a;</Code></Error>")]
    public async Task NegativeProbe_DoesNotReportOtherOrMalformedProviderResponses(string body)
    {
        using var client = new HttpClient(new CaptureHandler(body));
        var result = await SignedLengthProbe.UploadMismatchedAsync(client, Url, RunId, SignedLengthProbe.CreateObjects(RunId)[1]);

        Assert.Equal(403, result.Status);
        Assert.Null(result.Code);
    }

    private sealed class CaptureHandler(string body) : HttpMessageHandler
    {
        public HttpMethod? Method { get; private set; }
        public long? Length { get; private set; }
        public string? ContentType { get; private set; }
        public byte[]? Bytes { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Method = request.Method;
            Length = request.Content?.Headers.ContentLength;
            ContentType = request.Content?.Headers.ContentType?.MediaType;
            Bytes = request.Content is null ? null : await request.Content.ReadAsByteArrayAsync(cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.Forbidden) { Content = new StringContent(body) };
        }
    }
}
