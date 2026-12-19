using System.Net;
using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Options;
using ReceiptFish.Web.Application.Uploads;

namespace ReceiptFish.Web.Infrastructure.Storage;

public sealed class BackblazeFileStorageService(IAmazonS3 client, IOptions<BackblazeStorageOptions> options) : IVerifiedFileStorageService
{
    private const string ProviderName = "BackblazeB2";
    private readonly BackblazeStorageOptions options = options.Value;

    public async Task<CreateUploadUrlResult> CreateUploadUrlAsync(
        long accountId,
        long companyId,
        string fileName,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (accountId <= 0 || companyId <= 0 || string.IsNullOrWhiteSpace(contentType))
        {
            throw new ArgumentException("A valid account, company, and content type are required.");
        }

        var bucketName = GetBucketName();
        var objectKey = $"accounts/{accountId}/companies/{companyId}/web/{Guid.NewGuid():N}";
        var expiresUtc = DateTimeOffset.UtcNow.AddMinutes(5);
        var uploadUrl = await client.GetPreSignedURLAsync(new GetPreSignedUrlRequest
        {
            BucketName = bucketName,
            Key = objectKey,
            Verb = HttpVerb.PUT,
            ContentType = contentType,
            Expires = expiresUtc.UtcDateTime
        });

        cancellationToken.ThrowIfCancellationRequested();
        return new CreateUploadUrlResult(ProviderName, bucketName, objectKey, uploadUrl, expiresUtc);
    }

    public async Task<StoredObjectInfo?> GetStoredObjectAsync(string objectKey, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(objectKey))
        {
            throw new ArgumentException("An object key is required.", nameof(objectKey));
        }

        var bucketName = GetBucketName();
        try
        {
            var response = await client.GetObjectMetadataAsync(new GetObjectMetadataRequest
            {
                BucketName = bucketName,
                Key = objectKey
            }, cancellationToken);

            if (string.IsNullOrWhiteSpace(response.VersionId) || response.VersionId == "null")
            {
                throw new InvalidOperationException("The uploaded object does not have an immutable version identifier.");
            }

            return new StoredObjectInfo(
                ProviderName,
                bucketName,
                objectKey,
                response.VersionId,
                response.Headers.ContentLength,
                response.Headers.ContentType ?? string.Empty);
        }
        catch (AmazonS3Exception ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    private string GetBucketName()
    {
        return !string.IsNullOrWhiteSpace(options.BucketName)
            ? options.BucketName
            : throw new InvalidOperationException("Backblaze bucket configuration is missing.");
    }
}
