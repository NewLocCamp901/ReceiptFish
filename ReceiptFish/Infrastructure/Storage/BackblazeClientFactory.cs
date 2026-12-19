using Amazon.Runtime;
using Amazon.S3;
using Microsoft.Extensions.Options;

namespace ReceiptFish.Web.Infrastructure.Storage;

public static class BackblazeClientFactory
{
    public static IAmazonS3 Create(IOptions<BackblazeStorageOptions> configuredOptions)
    {
        var options = configuredOptions.Value;
        if (!Uri.TryCreate(options.ServiceUrl, UriKind.Absolute, out var serviceUri)
            || serviceUri.Scheme != Uri.UriSchemeHttps
            || !string.IsNullOrEmpty(serviceUri.UserInfo)
            || string.IsNullOrWhiteSpace(options.Region)
            || string.IsNullOrWhiteSpace(options.BucketName)
            || string.IsNullOrWhiteSpace(options.ApplicationKeyId)
            || string.IsNullOrWhiteSpace(options.ApplicationKey))
        {
            throw new InvalidOperationException("Backblaze storage configuration is incomplete or invalid.");
        }

        return new AmazonS3Client(
            new BasicAWSCredentials(options.ApplicationKeyId, options.ApplicationKey),
            new AmazonS3Config
            {
                ServiceURL = serviceUri.AbsoluteUri,
                AuthenticationRegion = options.Region,
                ForcePathStyle = true
            });
    }
}
