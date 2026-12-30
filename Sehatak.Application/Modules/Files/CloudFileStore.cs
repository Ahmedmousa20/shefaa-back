using System.Net;
using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Logging;

namespace Sehatak.Application.Modules.Files;

/// <summary>Keeps the files in one private bucket. The browser never reaches the bucket, only this API does.</summary>
public class CloudFileStore : IFileStore
{
    private readonly AmazonS3Client _client;
    private readonly string _bucket;
    private readonly ILogger<CloudFileStore> _logger;

    public CloudFileStore(CloudStorageOptions options, ILogger<CloudFileStore> logger)
    {
        _bucket = options.Bucket;
        _logger = logger;
        _client = new AmazonS3Client(
            new BasicAWSCredentials(options.AccessKeyId, options.SecretAccessKey),
            new AmazonS3Config
            {
                ServiceURL = options.Endpoint,
                AuthenticationRegion = "auto",
                ForcePathStyle = true,
                Timeout = TimeSpan.FromSeconds(30)
            });
    }

    public async Task SaveAsync(string key, Stream content, string contentType) =>
        await _client.PutObjectAsync(new PutObjectRequest
        {
            BucketName = _bucket,
            Key = key,
            InputStream = content,
            ContentType = contentType,
            AutoCloseStream = false,
            // R2 refuses uploads without these two:
            // https://developers.cloudflare.com/r2/examples/aws/aws-sdk-net
            DisablePayloadSigning = true,
            DisableDefaultChecksumValidation = true
        });

    public async Task<Stream?> OpenAsync(string key)
    {
        try
        {
            return (await _client.GetObjectAsync(_bucket, key)).ResponseStream;
        }
        catch (AmazonS3Exception ex) when (ex.ErrorCode == "NoSuchKey")
        {
            return null;
        }
    }

    public async Task<bool> ExistsAsync(string key)
    {
        try
        {
            await _client.GetObjectMetadataAsync(_bucket, key);
            return true;
        }
        catch (AmazonS3Exception ex) when (ex.StatusCode == HttpStatusCode.NotFound)
        {
            return false;
        }
    }

    // Files are deleted after the record is saved, so a failure only leaves an unused file behind
    public async Task DeleteAsync(string key)
    {
        try
        {
            await _client.DeleteObjectAsync(_bucket, key);
        }
        catch (Exception ex) when (ex is AmazonClientException or HttpRequestException or OperationCanceledException)
        {
            _logger.LogWarning(ex, "Could not delete {Key} from the cloud storage", key);
        }
    }
}
