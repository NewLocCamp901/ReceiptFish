using System.Net;
using System.Reflection;
using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Options;
using ReceiptFish.Web.Infrastructure.Storage;
using Xunit;

namespace ReceiptFish.Tests;

public sealed class BackblazeFileStorageServiceTests
{
    [Fact]
    public async Task CreateUploadUrlAsync_CreatesScopedShortLivedPutUrl()
    {
        var client = DispatchProxy.Create<IAmazonS3, S3Proxy>();
        var proxy = (S3Proxy)client;
        var service = CreateService(client);
        var before = DateTimeOffset.UtcNow;

        var result = await service.CreateUploadUrlAsync(17, 42, "../../unsafe.pdf", "application/pdf");

        Assert.Equal("BackblazeB2", result.StorageProvider);
        Assert.Equal("test-bucket", result.BucketName);
        Assert.StartsWith("accounts/17/companies/42/web/", result.ObjectKey);
        Assert.DoesNotContain("unsafe", result.ObjectKey);
        Assert.Equal("https://example.test/signed", result.UploadUrl);
        Assert.InRange(result.ExpiresUtc, before.AddMinutes(5), DateTimeOffset.UtcNow.AddMinutes(5));
        Assert.NotNull(proxy.SignedRequest);
        Assert.Equal(HttpVerb.PUT, proxy.SignedRequest.Verb);
        Assert.Equal(result.ObjectKey, proxy.SignedRequest.Key);
        Assert.Equal("application/pdf", proxy.SignedRequest.ContentType);
    }

    [Fact]
    public async Task GetStoredObjectAsync_ReturnsProviderMetadataAndVersion()
    {
        var client = DispatchProxy.Create<IAmazonS3, S3Proxy>();
        var proxy = (S3Proxy)client;
        proxy.Metadata.VersionId = "version-123";
        proxy.Metadata.Headers.ContentLength = 1234;
        proxy.Metadata.Headers.ContentType = "image/png";
        var service = CreateService(client);

        var result = await service.GetStoredObjectAsync("accounts/1/companies/2/web/key");

        Assert.NotNull(result);
        Assert.Equal("version-123", result.VersionId);
        Assert.Equal(1234, result.FileSizeBytes);
        Assert.Equal("image/png", result.ContentType);
        Assert.Equal("test-bucket", proxy.MetadataRequest?.BucketName);
        Assert.Equal(result.ObjectKey, proxy.MetadataRequest?.Key);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("null")]
    public async Task GetStoredObjectAsync_RejectsMissingVersion(string? version)
    {
        var client = DispatchProxy.Create<IAmazonS3, S3Proxy>();
        ((S3Proxy)client).Metadata.VersionId = version!;
        var service = CreateService(client);

        await Assert.ThrowsAsync<InvalidOperationException>(() => service.GetStoredObjectAsync("key"));
    }

    [Fact]
    public async Task GetStoredObjectAsync_ReturnsNullForMissingObject()
    {
        var client = DispatchProxy.Create<IAmazonS3, S3Proxy>();
        ((S3Proxy)client).Error = new AmazonS3Exception("not found") { StatusCode = HttpStatusCode.NotFound };
        var service = CreateService(client);

        Assert.Null(await service.GetStoredObjectAsync("key"));
    }

    [Fact]
    public async Task GetStoredObjectAsync_DoesNotHideAccessFailures()
    {
        var client = DispatchProxy.Create<IAmazonS3, S3Proxy>();
        ((S3Proxy)client).Error = new AmazonS3Exception("forbidden") { StatusCode = HttpStatusCode.Forbidden };
        var service = CreateService(client);

        await Assert.ThrowsAsync<AmazonS3Exception>(() => service.GetStoredObjectAsync("key"));
    }

    [Fact]
    public async Task CreateUploadUrlAsync_UsesS3SignatureWithoutNetworkAccess()
    {
        var options = Options.Create(new BackblazeStorageOptions
        {
            ServiceUrl = "https://s3.us-west-004.backblazeb2.com",
            Region = "us-west-004",
            BucketName = "test-bucket",
            ApplicationKeyId = "test-key-id",
            ApplicationKey = "test-secret-key"
        });
        using var client = BackblazeClientFactory.Create(options);
        var service = new BackblazeFileStorageService(client, options);

        var result = await service.CreateUploadUrlAsync(1, 2, "receipt.pdf", "application/pdf");

        var uri = new Uri(result.UploadUrl);
        Assert.Equal(Uri.UriSchemeHttps, uri.Scheme);
        Assert.Equal("s3.us-west-004.backblazeb2.com", uri.Host);
        Assert.Contains("/test-bucket/", uri.AbsolutePath);
        Assert.Contains("X-Amz-Algorithm=AWS4-HMAC-SHA256", uri.Query);
        Assert.Contains("X-Amz-Signature=", uri.Query);
    }

    [Fact]
    public async Task PresignedPut_CanSignContentLengthWithoutNetworkAccess()
    {
        var options = Options.Create(new BackblazeStorageOptions
        {
            ServiceUrl = "https://s3.us-west-004.backblazeb2.com",
            Region = "us-west-004",
            BucketName = "test-bucket",
            ApplicationKeyId = "test-key-id",
            ApplicationKey = "test-secret-key"
        });
        using var client = BackblazeClientFactory.Create(options);
        var request = new GetPreSignedUrlRequest
        {
            BucketName = "test-bucket",
            Key = "test-object",
            Verb = HttpVerb.PUT,
            ContentType = "application/pdf",
            Expires = DateTime.UtcNow.AddMinutes(5)
        };
        request.Headers.ContentLength = 1024;

        var url = await client.GetPreSignedURLAsync(request);
        var signedHeaders = new Uri(url).Query.TrimStart('?').Split('&')
            .Single(part => part.StartsWith("X-Amz-SignedHeaders=", StringComparison.OrdinalIgnoreCase))
            .Split('=', 2)[1];
        request.Headers.ContentLength = 1025;
        var differentLengthUrl = await client.GetPreSignedURLAsync(request);
        var signature = new Uri(url).Query.TrimStart('?').Split('&')
            .Single(part => part.StartsWith("X-Amz-Signature=", StringComparison.OrdinalIgnoreCase));
        var differentSignature = new Uri(differentLengthUrl).Query.TrimStart('?').Split('&')
            .Single(part => part.StartsWith("X-Amz-Signature=", StringComparison.OrdinalIgnoreCase));

        Assert.Contains("content-length", Uri.UnescapeDataString(signedHeaders).Split(';'));
        Assert.NotEqual(signature, differentSignature);
    }

    [Theory]
    [InlineData("")]
    [InlineData("http://example.test")]
    [InlineData("https://user:password@example.test")]
    public void ClientFactory_RejectsInvalidConfiguration(string serviceUrl)
    {
        var options = Options.Create(new BackblazeStorageOptions
        {
            ServiceUrl = serviceUrl,
            Region = "test-region",
            BucketName = "test-bucket",
            ApplicationKeyId = "test-key-id",
            ApplicationKey = "test-secret-key"
        });

        Assert.Throws<InvalidOperationException>(() => BackblazeClientFactory.Create(options));
    }

    private static BackblazeFileStorageService CreateService(IAmazonS3 client) =>
        new(client, Options.Create(new BackblazeStorageOptions { BucketName = "test-bucket" }));

    public class S3Proxy : DispatchProxy
    {
        public GetPreSignedUrlRequest? SignedRequest { get; private set; }
        public GetObjectMetadataRequest? MetadataRequest { get; private set; }
        public GetObjectMetadataResponse Metadata { get; } = new();
        public AmazonS3Exception? Error { get; set; }

        protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
        {
            return targetMethod?.Name switch
            {
                nameof(IAmazonS3.GetPreSignedURLAsync) => Sign((GetPreSignedUrlRequest)args![0]!),
                nameof(IAmazonS3.GetObjectMetadataAsync) => GetMetadata((GetObjectMetadataRequest)args![0]!),
                _ => throw new NotSupportedException(targetMethod?.Name)
            };
        }

        private Task<string> Sign(GetPreSignedUrlRequest request)
        {
            SignedRequest = request;
            return Task.FromResult("https://example.test/signed");
        }

        private Task<GetObjectMetadataResponse> GetMetadata(GetObjectMetadataRequest request)
        {
            MetadataRequest = request;
            return Error is null
                ? Task.FromResult(Metadata)
                : Task.FromException<GetObjectMetadataResponse>(Error);
        }
    }
}
