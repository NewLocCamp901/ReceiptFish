using System.Reflection;
using Amazon.S3;
using Amazon.S3.Model;
using ReceiptFish.LiveUploadHarness;
using Xunit;

namespace ReceiptFish.LiveUploadHarness.Tests;

public sealed class OwnedObjectCleanerTests
{
    private static readonly byte[] TestBytes = [1, 2, 3];

    [Fact]
    public async Task VerifyAsync_ReadsTheExactVersionWithoutDeletingIt()
    {
        var client = CreateClient(out var fake);
        fake.Lists.Enqueue(List(new S3ObjectVersion { Key = "key", VersionId = "version" }));

        await OwnedObjectCleaner.VerifyAsync(client, "bucket", "key", "version", TestBytes);

        Assert.NotNull(fake.Fetched);
        Assert.Equal("version", fake.Fetched.VersionId);
        Assert.Null(fake.Deleted);
    }

    [Fact]
    public async Task DeleteAsync_DeletesOnlyTheExactMatchingVersion()
    {
        var client = CreateClient(out var fake);
        fake.Lists.Enqueue(List(new S3ObjectVersion { Key = "key", VersionId = "version" },
            new S3ObjectVersion { Key = "key-other", VersionId = "unrelated" }));
        fake.Lists.Enqueue(List(new S3ObjectVersion { Key = "key-other", VersionId = "unrelated" }));

        await OwnedObjectCleaner.DeleteAsync(client, "bucket", "key", "version", TestBytes);

        Assert.NotNull(fake.Deleted);
        Assert.Equal("bucket", fake.Deleted.BucketName);
        Assert.Equal("key", fake.Deleted.Key);
        Assert.Equal("version", fake.Deleted.VersionId);
        Assert.Equal("version", fake.Fetched?.VersionId);
    }

    [Theory]
    [InlineData("wrong", false, false)]
    [InlineData("version", true, false)]
    [InlineData("version", false, true)]
    public async Task DeleteAsync_RejectsWrongVersionDeleteMarkerOrTruncatedListing(string version, bool marker, bool truncated)
    {
        var client = CreateClient(out var fake);
        var response = List(new S3ObjectVersion { Key = "key", VersionId = version, IsDeleteMarker = marker });
        response.IsTruncated = truncated;
        fake.Lists.Enqueue(response);

        await Assert.ThrowsAsync<InvalidOperationException>(() => OwnedObjectCleaner.DeleteAsync(client, "bucket", "key", "version", TestBytes));

        Assert.Null(fake.Deleted);
        Assert.Null(fake.Fetched);
    }

    [Fact]
    public async Task DeleteAsync_RejectsMultipleVersions()
    {
        var client = CreateClient(out var fake);
        fake.Lists.Enqueue(List(new S3ObjectVersion { Key = "key", VersionId = "version" },
            new S3ObjectVersion { Key = "key", VersionId = "another" }));

        await Assert.ThrowsAsync<InvalidOperationException>(() => OwnedObjectCleaner.DeleteAsync(client, "bucket", "key", "version", TestBytes));

        Assert.Null(fake.Deleted);
    }

    [Fact]
    public async Task DeleteAsync_RejectsDifferentObjectBytes()
    {
        var client = CreateClient(out var fake);
        fake.Bytes = [1, 2, 4];
        fake.Lists.Enqueue(List(new S3ObjectVersion { Key = "key", VersionId = "version" }));

        await Assert.ThrowsAsync<InvalidOperationException>(() => OwnedObjectCleaner.DeleteAsync(client, "bucket", "key", "version", TestBytes));

        Assert.Null(fake.Deleted);
    }

    [Fact]
    public async Task DeleteAsync_FailsWhenDeletionCannotBeVerified()
    {
        var client = CreateClient(out var fake);
        fake.Lists.Enqueue(List(new S3ObjectVersion { Key = "key", VersionId = "version" }));
        fake.Lists.Enqueue(List(new S3ObjectVersion { Key = "key", VersionId = "version" }));

        await Assert.ThrowsAsync<InvalidOperationException>(() => OwnedObjectCleaner.DeleteAsync(client, "bucket", "key", "version", TestBytes));

        Assert.NotNull(fake.Deleted);
    }

    [Fact]
    public async Task EnsureAbsentAsync_RejectsAnExistingExactKey()
    {
        var client = CreateClient(out var fake);
        fake.Lists.Enqueue(List(new S3ObjectVersion { Key = "key", VersionId = "version" }));

        await Assert.ThrowsAsync<InvalidOperationException>(() => OwnedObjectCleaner.EnsureAbsentAsync(client, "bucket", "key"));

        Assert.Null(fake.Deleted);
    }

    private static ListVersionsResponse List(params S3ObjectVersion[] versions) => new() { Versions = [.. versions] };

    private static IAmazonS3 CreateClient(out S3Proxy proxy)
    {
        var client = DispatchProxy.Create<IAmazonS3, S3Proxy>();
        proxy = (S3Proxy)client;
        return client;
    }

    public class S3Proxy : DispatchProxy
    {
        public Queue<ListVersionsResponse> Lists { get; } = new();
        public byte[] Bytes { get; set; } = TestBytes;
        public DeleteObjectRequest? Deleted { get; private set; }
        public GetObjectRequest? Fetched { get; private set; }

        protected override object? Invoke(MethodInfo? method, object?[]? args) => method?.Name switch
        {
            nameof(IAmazonS3.ListVersionsAsync) => Task.FromResult(Lists.Dequeue()),
            nameof(IAmazonS3.GetObjectAsync) => Get((GetObjectRequest)args![0]!),
            nameof(IAmazonS3.DeleteObjectAsync) => Delete((DeleteObjectRequest)args![0]!),
            _ => throw new NotSupportedException(method?.Name)
        };

        private Task<GetObjectResponse> Get(GetObjectRequest request)
        {
            Fetched = request;
            var response = new GetObjectResponse { ResponseStream = new MemoryStream(Bytes), ContentLength = Bytes.Length };
            return Task.FromResult(response);
        }

        private Task<DeleteObjectResponse> Delete(DeleteObjectRequest request)
        {
            Deleted = request;
            return Task.FromResult(new DeleteObjectResponse());
        }
    }
}
