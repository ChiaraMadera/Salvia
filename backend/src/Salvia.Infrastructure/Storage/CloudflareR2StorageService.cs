using System.Text;
using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Configuration;
using Salvia.Application.Abstractions;

namespace Salvia.Infrastructure.Storage;

public sealed class CloudflareR2StorageService : IFileStorageService
{
    private const int PresignedUrlTtlSeconds = 300;
    private readonly IConfiguration _configuration;

    public CloudflareR2StorageService(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public async Task<PresignedUrlResult> CreateUploadUrlAsync(
        string storageKey,
        string contentType,
        long sizeBytes,
        CancellationToken ct)
    {
        (AmazonS3Client client, string bucketName) = CreateClient();
        using (client)
        {
            GetPreSignedUrlRequest request = new()
            {
                BucketName = bucketName,
                Key = storageKey,
                Verb = HttpVerb.PUT,
                ContentType = contentType,
                Expires = DateTime.UtcNow.AddSeconds(PresignedUrlTtlSeconds),
            };
            request.Headers.ContentLength = sizeBytes;

            string url = await client.GetPreSignedURLAsync(request);
            return new PresignedUrlResult(url, PresignedUrlTtlSeconds);
        }
    }

    public async Task<PresignedUrlResult> CreateDownloadUrlAsync(
        string storageKey,
        string fileName,
        string contentType,
        CancellationToken ct)
    {
        (AmazonS3Client client, string bucketName) = CreateClient();
        using (client)
        {
            GetPreSignedUrlRequest request = new()
            {
                BucketName = bucketName,
                Key = storageKey,
                Verb = HttpVerb.GET,
                Expires = DateTime.UtcNow.AddSeconds(PresignedUrlTtlSeconds),
                ResponseHeaderOverrides = new ResponseHeaderOverrides
                {
                    ContentDisposition = BuildSafeContentDisposition(fileName),
                    ContentType = contentType,
                },
            };

            string url = await client.GetPreSignedURLAsync(request);
            return new PresignedUrlResult(url, PresignedUrlTtlSeconds);
        }
    }

    public async Task DeleteObjectAsync(string storageKey, CancellationToken ct)
    {
        (AmazonS3Client client, string bucketName) = CreateClient();
        using (client)
        {
            await client.DeleteObjectAsync(new DeleteObjectRequest
            {
                BucketName = bucketName,
                Key = storageKey,
            }, ct);
        }
    }

    private static string BuildSafeContentDisposition(string fileName)
    {
        StringBuilder asciiFallback = new(fileName.Length);
        foreach (char c in fileName)
        {
            if (char.IsControl(c) || c is '"' or '\\' or ';')
            {
                continue;
            }

            asciiFallback.Append(c <= 127 ? c : '_');
        }

        string safeAscii = asciiFallback.Length > 0 ? asciiFallback.ToString() : "study-file";
        string utf8Encoded = Uri.EscapeDataString(fileName);
        return $"inline; filename=\"{safeAscii}\"; filename*=UTF-8''{utf8Encoded}";
    }

    private (AmazonS3Client Client, string BucketName) CreateClient()
    {
        string accountId = RequireSetting("R2:AccountId");
        string accessKeyId = RequireSetting("R2:AccessKeyId");
        string secretAccessKey = RequireSetting("R2:SecretAccessKey");
        string bucketName = RequireSetting("R2:BucketName");

        AmazonS3Config config = new()
        {
            ServiceURL = $"https://{accountId}.r2.cloudflarestorage.com",
            ForcePathStyle = true,
            AuthenticationRegion = "auto",
            RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED,
            ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED,
        };

        BasicAWSCredentials credentials = new(accessKeyId, secretAccessKey);
        return (new AmazonS3Client(credentials, config), bucketName);
    }

    private string RequireSetting(string key)
    {
        string? value = _configuration[key];
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new InvalidOperationException($"{key} is not configured.");
        }

        return value;
    }
}
