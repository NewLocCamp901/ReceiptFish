using System.Reflection;
using System.Text.Json;
using Amazon.S3;
using Amazon.S3.Model;
using ReceiptFish.LiveUploadHarness;
using Xunit;

namespace ReceiptFish.LiveUploadHarness.Tests;

public sealed class SignedLengthProbeSafetyTests
{
    [Fact]
    public void SelectVersion_OnlyUsesExactKey()
    {
        var response = new ListVersionsResponse { Versions = [
            new S3ObjectVersion { Key = "test-key-other", VersionId = "other" },
            new S3ObjectVersion { Key = "test-key", VersionId = "owned" }
        ] };

        Assert.Equal("owned", SignedLengthProbeSafety.SelectVersion(response, "test-key"));
    }

    [Fact]
    public void SelectVersion_ReturnsNullForAbsentExactKey()
    {
        var response = new ListVersionsResponse { Versions = [new S3ObjectVersion { Key = "test-key-other", VersionId = "other" }] };

        Assert.Null(SignedLengthProbeSafety.SelectVersion(response, "test-key"));
    }

    [Theory]
    [InlineData(null, false, false)]
    [InlineData("", false, false)]
    [InlineData("null", false, false)]
    [InlineData("version", true, false)]
    [InlineData("version", false, true)]
    public void SelectVersion_RejectsUnusableVersions(string? version, bool marker, bool truncated)
    {
        var response = new ListVersionsResponse
        {
            IsTruncated = truncated,
            Versions = [new S3ObjectVersion { Key = "test-key", VersionId = version!, IsDeleteMarker = marker }]
        };

        Assert.Throws<InvalidOperationException>(() => SignedLengthProbeSafety.SelectVersion(response, "test-key"));
    }

    [Fact]
    public void SelectVersion_RejectsMultipleVersions()
    {
        var response = new ListVersionsResponse { Versions = [
            new S3ObjectVersion { Key = "test-key", VersionId = "first" },
            new S3ObjectVersion { Key = "test-key", VersionId = "second" }
        ] };

        Assert.Throws<InvalidOperationException>(() => SignedLengthProbeSafety.SelectVersion(response, "test-key"));
    }

    [Fact]
    public void SelectVersion_RejectsMissingKey()
    {
        Assert.Throws<InvalidOperationException>(() => SignedLengthProbeSafety.SelectVersion(new ListVersionsResponse(), ""));
    }

    [Fact]
    public void ProbeObjects_AreRunScopedVersionedAndHaveExpectedSizes()
    {
        const string runId = "0123456789abcdef0123456789abcdef";
        var objects = SignedLengthProbe.CreateObjects(runId);
        var legacyObjects = SignedLengthProbe.CreateObjects(runId, SignedLengthProbe.LegacyProbeVersion);

        Assert.Equal(3, objects.Select(x => x.Key).Distinct().Count());
        Assert.All(objects, x => Assert.StartsWith($"receiptfish-size-probe/{runId}/", x.Key));
        Assert.Equal(new[] { 1024, 2048, SignedLengthProbe.CurrentOversizedLength }, objects.Select(x => x.Size));
        Assert.All(objects, x => Assert.Equal(SignedLengthProbe.CurrentProbeVersion, x.ProbeVersion));
        Assert.Equal(new[] { 1024, 2048, 5 * 1024 * 1024 + 1 }, legacyObjects.Select(x => x.Size));
        Assert.All(legacyObjects, x => Assert.Equal(SignedLengthProbe.LegacyProbeVersion, x.ProbeVersion));
        Assert.All(objects.Concat(legacyObjects), x => Assert.Equal(x.Size, SignedLengthProbe.TestBytes(runId, x).Length));
        Assert.True(SignedLengthProbe.IsKnownObjectSet(runId, objects));
        Assert.True(SignedLengthProbe.IsKnownObjectSet(runId, legacyObjects));
        Assert.False(SignedLengthProbe.IsKnownObjectSet(runId, [.. objects.Take(2), objects[2] with { Size = objects[2].Size - 1 }]));
        Assert.Throws<ArgumentException>(() => SignedLengthProbe.CreateObjects("invalid"));
        Assert.Throws<ArgumentOutOfRangeException>(() => SignedLengthProbe.CreateObjects(runId, 99));
        Assert.Throws<InvalidOperationException>(() => SignedLengthProbe.TestBytes(runId, objects[0] with { Key = "unrelated" }));
    }

    [Fact]
    public void LegacyObjectJsonWithoutProbeVersionDefaultsToLegacyLayout()
    {
        const string runId = "0123456789abcdef0123456789abcdef";
        var json = $$"""
            [
              { "Key": "receiptfish-size-probe/{{runId}}/matching", "Size": 1024, "CaseNumber": 0 },
              { "Key": "receiptfish-size-probe/{{runId}}/mismatched", "Size": 2048, "CaseNumber": 1 },
              { "Key": "receiptfish-size-probe/{{runId}}/oversized", "Size": 5242881, "CaseNumber": 2 }
            ]
            """;

        var objects = JsonSerializer.Deserialize<SignedLengthProbeObject[]>(json)!;

        Assert.All(objects, x => Assert.Equal(SignedLengthProbe.LegacyProbeVersion, x.ProbeVersion));
        Assert.True(SignedLengthProbe.IsKnownObjectSet(runId, objects));
    }

    [Fact]
    public void ValidateSignedUrl_RequiresHttpsAndSignedContentLength()
    {
        SignedLengthProbe.ValidateSignedUrl("https://example.test/key?X-Amz-SignedHeaders=content-length%3Bhost");
        Assert.Throws<InvalidOperationException>(() => SignedLengthProbe.ValidateSignedUrl("http://example.test/key?X-Amz-SignedHeaders=content-length"));
        Assert.Throws<InvalidOperationException>(() => SignedLengthProbe.ValidateSignedUrl("https://example.test/key?X-Amz-SignedHeaders=host"));
        Assert.Throws<InvalidOperationException>(() => SignedLengthProbe.ValidateSignedUrl("https://example.test/key?X-Amz-SignedHeaders=content-length&X-Amz-SignedHeaders=host"));
    }

    [Theory]
    [InlineData("Page.EvaluateAsync: TypeError: Failed to fetch at https://example.test/path?X-Amz-Signature=secret", "PlaywrightException, browser fetch rejected")]
    [InlineData("Page.EvaluateAsync: net::ERR_ABORTED at https://example.test/path?X-Amz-Signature=secret", "PlaywrightException, net::ERR_ABORTED")]
    [InlineData("Page.EvaluateAsync: failure at https://example.test/path?X-Amz-Signature=secret", "PlaywrightException")]
    public void DescribePlaywrightFailure_ReturnsOnlySafeClassification(string message, string expected)
    {
        var classification = SignedLengthProbeSafety.DescribePlaywrightFailure(message);

        Assert.Equal(expected, classification);
        Assert.DoesNotContain("example.test", classification);
        Assert.DoesNotContain("secret", classification);
    }

    [Fact]
    public async Task Cleanup_DeletesOnlyTheMatchingTestVersion()
    {
        const string runId = "0123456789abcdef0123456789abcdef";
        var item = SignedLengthProbe.CreateObjects(runId)[0];
        var client = DispatchProxy.Create<IAmazonS3, OwnedObjectCleanerTests.S3Proxy>();
        var fake = (OwnedObjectCleanerTests.S3Proxy)client;
        fake.Bytes = SignedLengthProbe.TestBytes(runId, item);
        var found = new ListVersionsResponse { Versions = [new S3ObjectVersion { Key = item.Key, VersionId = "version" }] };
        fake.Lists.Enqueue(found);
        fake.Lists.Enqueue(found);
        for (var i = 0; i < 5; i++) fake.Lists.Enqueue(new ListVersionsResponse());

        var present = await SignedLengthProbe.CleanupAsync(client, "bucket", runId);

        Assert.Equal(new[] { true, false, false }, present);
        Assert.Equal(item.Key, fake.Deleted?.Key);
        Assert.Equal("version", fake.Deleted?.VersionId);
    }

    [Fact]
    public async Task Cleanup_RefusesAmbiguousOrUnownedObject()
    {
        const string runId = "0123456789abcdef0123456789abcdef";
        var item = SignedLengthProbe.CreateObjects(runId)[0];
        var client = DispatchProxy.Create<IAmazonS3, OwnedObjectCleanerTests.S3Proxy>();
        var fake = (OwnedObjectCleanerTests.S3Proxy)client;
        var found = new ListVersionsResponse { Versions = [new S3ObjectVersion { Key = item.Key, VersionId = "version" }] };
        fake.Lists.Enqueue(found);
        fake.Lists.Enqueue(found);
        fake.Bytes = new byte[item.Size];

        await Assert.ThrowsAsync<InvalidOperationException>(() => SignedLengthProbe.CleanupAsync(client, "bucket", runId));
        Assert.Null(fake.Deleted);
    }
}
