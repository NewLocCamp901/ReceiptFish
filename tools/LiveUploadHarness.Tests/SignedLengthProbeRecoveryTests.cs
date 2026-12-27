using System.Reflection;
using Amazon.S3;
using Amazon.S3.Model;
using ReceiptFish.LiveUploadHarness;
using Xunit;

namespace ReceiptFish.LiveUploadHarness.Tests;

public sealed class SignedLengthProbeRecoveryTests
{
    private const string RunId = "0123456789abcdef0123456789abcdef";
    private static readonly DateTimeOffset Now = DateTimeOffset.UtcNow;
    private static SignedLengthProbeManifest Manifest() => new(RunId, "bucket", "https://example.test", Now.AddMinutes(-6), SignedLengthProbe.CreateObjects(RunId));

    [Fact]
    public void Validate_RequiresMatchingIdentityAndExpiredGracePeriod()
    {
        var manifest = Manifest();
        SignedLengthProbeRecovery.Validate(manifest, RunId, "bucket", "https://example.test", Now, false);
        Assert.Throws<InvalidOperationException>(() => SignedLengthProbeRecovery.Validate(manifest, RunId, "other", "https://example.test", Now, false));
        Assert.Throws<InvalidOperationException>(() => SignedLengthProbeRecovery.Validate(manifest, RunId, "bucket", "https://other.test", Now, false));
        Assert.Throws<InvalidOperationException>(() => SignedLengthProbeRecovery.Validate(manifest with { RunId = "wrong" }, RunId, "bucket", "https://example.test", Now, false));
        Assert.Throws<InvalidOperationException>(() => SignedLengthProbeRecovery.Validate(manifest with { Objects = [manifest.Objects[0] with { Key = "unrelated" }] }, RunId, "bucket", "https://example.test", Now, false));
        Assert.Throws<InvalidOperationException>(() => SignedLengthProbeRecovery.Validate(manifest with { ExpiresUtc = Now.AddMinutes(-4) }, RunId, "bucket", "https://example.test", Now, false));
        SignedLengthProbeRecovery.Validate(manifest with { ExpiresUtc = Now.AddMinutes(1) }, RunId, "bucket", "https://example.test", Now, true);
    }

    [Fact]
    public void Validate_AcceptsLegacyManifestLayout()
    {
        var manifest = Manifest() with { Objects = SignedLengthProbe.CreateObjects(RunId, SignedLengthProbe.LegacyProbeVersion) };

        SignedLengthProbeRecovery.Validate(manifest, RunId, "bucket", "https://example.test", Now, false);
    }

    [Fact]
    public async Task InspectionIsReadOnlyAndRecoveryDeletesOnlyVerifiedVersion()
    {
        var item = SignedLengthProbe.CreateObjects(RunId)[0];
        var client = DispatchProxy.Create<IAmazonS3, OwnedObjectCleanerTests.S3Proxy>();
        var fake = (OwnedObjectCleanerTests.S3Proxy)client;
        fake.Bytes = SignedLengthProbe.TestBytes(RunId, item);
        var found = new ListVersionsResponse { Versions = [new S3ObjectVersion { Key = item.Key, VersionId = "version" }] };
        fake.Lists.Enqueue(found);
        fake.Lists.Enqueue(found);
        for (var i = 0; i < 4; i++) fake.Lists.Enqueue(new ListVersionsResponse());

        var versions = await SignedLengthProbeRecovery.InspectAsync(client, "bucket", RunId);
        Assert.Equal(new string?[] { "version", null, null }, versions);
        Assert.Null(fake.Deleted);

        fake.Lists.Enqueue(found);
        for (var i = 0; i < 3; i++) fake.Lists.Enqueue(new ListVersionsResponse());
        await SignedLengthProbeRecovery.DeleteInspectedAsync(client, "bucket", RunId, versions);
        Assert.Equal(item.Key, fake.Deleted?.Key);
        Assert.Equal("version", fake.Deleted?.VersionId);
    }

    [Fact]
    public async Task LegacyInspectionAndRecoveryUseTheManifestPayloadShape()
    {
        var objects = SignedLengthProbe.CreateObjects(RunId, SignedLengthProbe.LegacyProbeVersion);
        var item = objects[2];
        var client = DispatchProxy.Create<IAmazonS3, OwnedObjectCleanerTests.S3Proxy>();
        var fake = (OwnedObjectCleanerTests.S3Proxy)client;
        fake.Bytes = SignedLengthProbe.TestBytes(RunId, item);
        var found = new ListVersionsResponse { Versions = [new S3ObjectVersion { Key = item.Key, VersionId = "legacy-version" }] };
        fake.Lists.Enqueue(new ListVersionsResponse());
        fake.Lists.Enqueue(new ListVersionsResponse());
        fake.Lists.Enqueue(new ListVersionsResponse());
        fake.Lists.Enqueue(new ListVersionsResponse());
        fake.Lists.Enqueue(found);
        fake.Lists.Enqueue(found);

        var versions = await SignedLengthProbeRecovery.InspectAsync(client, "bucket", RunId, objects);

        Assert.Equal(new string?[] { null, null, "legacy-version" }, versions);
        Assert.Equal(item.Size, fake.Bytes.Length);
        Assert.Null(fake.Deleted);

        fake.Lists.Enqueue(new ListVersionsResponse());
        fake.Lists.Enqueue(new ListVersionsResponse());
        fake.Lists.Enqueue(found);
        fake.Lists.Enqueue(new ListVersionsResponse());
        await SignedLengthProbeRecovery.DeleteInspectedAsync(client, "bucket", RunId, versions, objects);

        Assert.Equal(item.Key, fake.Deleted?.Key);
        Assert.Equal("legacy-version", fake.Deleted?.VersionId);
    }

    [Fact]
    public async Task RecoveryRefusesChangedVersion()
    {
        var item = SignedLengthProbe.CreateObjects(RunId)[0];
        var client = DispatchProxy.Create<IAmazonS3, OwnedObjectCleanerTests.S3Proxy>();
        var fake = (OwnedObjectCleanerTests.S3Proxy)client;
        fake.Lists.Enqueue(new ListVersionsResponse { Versions = [new S3ObjectVersion { Key = item.Key, VersionId = "different" }] });

        await Assert.ThrowsAsync<InvalidOperationException>(() => SignedLengthProbeRecovery.DeleteInspectedAsync(client, "bucket", RunId, ["version", null, null]));
        Assert.Null(fake.Deleted);
    }

    [Fact]
    public async Task InspectionRefusesUnexpectedBytesWithoutDeleting()
    {
        var item = SignedLengthProbe.CreateObjects(RunId)[0];
        var client = DispatchProxy.Create<IAmazonS3, OwnedObjectCleanerTests.S3Proxy>();
        var fake = (OwnedObjectCleanerTests.S3Proxy)client;
        var found = new ListVersionsResponse { Versions = [new S3ObjectVersion { Key = item.Key, VersionId = "version" }] };
        fake.Lists.Enqueue(found);
        fake.Lists.Enqueue(found);
        fake.Bytes = new byte[item.Size];

        await Assert.ThrowsAsync<InvalidOperationException>(() => SignedLengthProbeRecovery.InspectAsync(client, "bucket", RunId));
        Assert.Null(fake.Deleted);
    }
}
