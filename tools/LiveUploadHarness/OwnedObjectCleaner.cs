using Amazon.S3;
using Amazon.S3.Model;

namespace ReceiptFish.LiveUploadHarness;

public static class OwnedObjectCleaner
{
    public static async Task DeleteAsync(IAmazonS3 storage, string bucket, string key, string versionId, byte[] expectedBytes, CancellationToken cancellationToken = default)
    {
        await VerifyAsync(storage, bucket, key, versionId, expectedBytes, cancellationToken);
        await storage.DeleteObjectAsync(new DeleteObjectRequest
        {
            BucketName = bucket,
            Key = key,
            VersionId = versionId
        }, cancellationToken);

        if ((await FindVersionsAsync(storage, bucket, key, cancellationToken)).Count != 0)
        {
            throw new InvalidOperationException("The test object version deletion could not be verified.");
        }
    }

    public static async Task VerifyAsync(IAmazonS3 storage, string bucket, string key, string versionId, byte[] expectedBytes, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(bucket) || string.IsNullOrWhiteSpace(key) ||
            string.IsNullOrWhiteSpace(versionId) || versionId == "null" || expectedBytes.Length == 0)
        {
            throw new InvalidOperationException("The exact test object identity is required.");
        }

        var versions = await FindVersionsAsync(storage, bucket, key, cancellationToken);
        if (versions.Count != 1 || versions[0].IsDeleteMarker == true || versions[0].VersionId != versionId)
        {
            throw new InvalidOperationException("The object version is ambiguous or does not match the test record.");
        }

        using var response = await storage.GetObjectAsync(new GetObjectRequest
        {
            BucketName = bucket,
            Key = key,
            VersionId = versionId
        }, cancellationToken);
        if (response.ContentLength != expectedBytes.Length)
        {
            throw new InvalidOperationException("The test object length does not match.");
        }

        var actual = new byte[expectedBytes.Length];
        await response.ResponseStream.ReadExactlyAsync(actual, cancellationToken);
        var extra = new byte[1];
        if (!actual.AsSpan().SequenceEqual(expectedBytes) || await response.ResponseStream.ReadAsync(extra, cancellationToken) != 0)
        {
            throw new InvalidOperationException("The test object content does not match.");
        }
    }

    public static async Task EnsureAbsentAsync(IAmazonS3 storage, string bucket, string key, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(bucket) || string.IsNullOrWhiteSpace(key) ||
            (await FindVersionsAsync(storage, bucket, key, cancellationToken)).Count != 0)
        {
            throw new InvalidOperationException("The unuploaded test object is not absent.");
        }
    }

    private static async Task<List<S3ObjectVersion>> FindVersionsAsync(IAmazonS3 storage, string bucket, string key, CancellationToken cancellationToken)
    {
        var response = await storage.ListVersionsAsync(new ListVersionsRequest { BucketName = bucket, Prefix = key }, cancellationToken);
        if (response.IsTruncated == true)
        {
            throw new InvalidOperationException("The test object version listing was truncated.");
        }

        return (response.Versions ?? []).Where(x => x.Key == key).ToList();
    }
}
