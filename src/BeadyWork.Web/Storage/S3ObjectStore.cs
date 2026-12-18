using System.Net;
using Amazon;
using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using BeadyWork.Web.Config;
using Microsoft.Extensions.Options;

namespace BeadyWork.Web.Storage;

/// <summary>Objects are private: no ACLs and no presigned links, so all access goes through the application.</summary>
public sealed class S3ObjectStore : IObjectStore, IDisposable
{
    private readonly ObjectStorageOptions _options;
    private readonly AmazonS3Client _client;
    private readonly ILogger<S3ObjectStore> _logger;

    public S3ObjectStore(IOptions<ObjectStorageOptions> options, ILogger<S3ObjectStore> logger)
    {
        _logger = logger;
        _options = options.Value;
        var config = new AmazonS3Config
        {
            ForcePathStyle = _options.ForcePathStyle,
            // Optional checksums are not supported by every S3-compatible service.
            RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED,
            ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED,
            Timeout = TimeSpan.FromSeconds(10),
            MaxErrorRetry = 1,
        };
        if (string.IsNullOrEmpty(_options.ServiceUrl))
        {
            config.RegionEndpoint = RegionEndpoint.GetBySystemName(_options.Region);
        }
        else
        {
            config.ServiceURL = _options.ServiceUrl;
            config.AuthenticationRegion = _options.Region;
        }

        // Without static keys the default chain is used, which picks up the pod's IAM role.
        _client = string.IsNullOrEmpty(_options.AccessKey)
            ? new AmazonS3Client(config)
            : new AmazonS3Client(_options.AccessKey, _options.SecretKey, config);
    }

    public Task PutAsync(string key, byte[] content, string contentType, CancellationToken cancel) =>
        Guard(async () =>
        {
            using var stream = new MemoryStream(content, writable: false);
            await _client.PutObjectAsync(
                new PutObjectRequest
                {
                    BucketName = _options.Bucket,
                    Key = key,
                    InputStream = stream,
                    ContentType = contentType,
                    UseChunkEncoding = false,
                },
                cancel);
            return true;
        });

    public Task<Stream?> GetAsync(string key, CancellationToken cancel) =>
        Guard<Stream?>(async () =>
        {
            try
            {
                var response = await _client.GetObjectAsync(_options.Bucket, key, cancel);
                return response.ResponseStream;
            }
            catch (AmazonS3Exception e) when (e.StatusCode == HttpStatusCode.NotFound)
            {
                return null;
            }
        });

    public Task DeleteAsync(string key, CancellationToken cancel) =>
        Guard(async () =>
        {
            await _client.DeleteObjectAsync(_options.Bucket, key, cancel);
            return true;
        });

    public void Dispose() => _client.Dispose();

    private async Task<T> Guard<T>(Func<Task<T>> action)
    {
        try
        {
            return await action();
        }
        catch (Exception e) when (e is AmazonServiceException or AmazonClientException or HttpRequestException or TaskCanceledException or IOException)
        {
            // The failure type and codes only: the message could name a user's object.
            var service = e as AmazonServiceException;
            _logger.LogWarning(
                "Object storage request failed: {Failure} {Status} {Code}",
                e.GetType().Name, service?.StatusCode, service?.ErrorCode);
            throw new ObjectStoreException(e);
        }
    }
}
