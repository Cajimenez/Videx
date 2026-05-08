using Amazon.S3;
using Amazon.S3.Model;
using Amazon.Runtime;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Videx.Application.Interfaces.Services;

namespace Videx.Infrastructure.Services;

/// <summary>
/// Cloudflare R2 implementation of IFileStorageService.
/// R2 is S3-compatible — uses AWSSDK.S3 with a custom ServiceURL.
/// Enable by setting Storage:Provider = "R2" in config.
/// </summary>
public class R2StorageService : IFileStorageService
{
    private readonly IAmazonS3 _s3;
    private readonly string _bucket;
    private readonly string _publicBaseUrl;
    private readonly ILogger<R2StorageService> _logger;

    public R2StorageService(IConfiguration config, ILogger<R2StorageService> logger)
    {
        _logger = logger;

        var accountId  = config["Storage:R2:AccountId"]
            ?? throw new InvalidOperationException("Storage:R2:AccountId is not configured.");
        var accessKey  = config["Storage:R2:AccessKeyId"]
            ?? throw new InvalidOperationException("Storage:R2:AccessKeyId is not configured.");
        var secretKey  = config["Storage:R2:SecretAccessKey"]
            ?? throw new InvalidOperationException("Storage:R2:SecretAccessKey is not configured.");

        _bucket        = config["Storage:R2:BucketName"]  ?? "videx-media";
        _publicBaseUrl = (config["Storage:R2:PublicBaseUrl"] ?? string.Empty).TrimEnd('/');

        var s3Config = new AmazonS3Config
        {
            ServiceURL   = $"https://{accountId}.r2.cloudflarestorage.com",
            ForcePathStyle = true,   // Required for R2
            RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED,
            ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED
        };

        _s3 = new AmazonS3Client(new BasicAWSCredentials(accessKey, secretKey), s3Config);
    }

    // ── Upload ─────────────────────────────────────────────────────────────

    public Task<string> UploadVideoAsync(IFormFile file, string folder, CancellationToken ct = default)
        => UploadAsync(file, folder, ct);

    public Task<string> UploadImageAsync(IFormFile file, string folder, CancellationToken ct = default)
        => UploadAsync(file, folder, ct);

    private async Task<string> UploadAsync(IFormFile file, string folder, CancellationToken ct)
    {
        var key = $"{folder.TrimEnd('/')}/{Guid.NewGuid()}{Path.GetExtension(file.FileName).ToLowerInvariant()}";

        // R2 does not support STREAMING-AWS4-HMAC-SHA256-PAYLOAD (chunked uploads).
        // Copy the file into a MemoryStream so the content length is known upfront,
        // then disable payload signing to use standard AWS4-HMAC-SHA256 instead.
        using var memStream = new MemoryStream();
        await file.CopyToAsync(memStream, ct);
        memStream.Position = 0;

        var request = new PutObjectRequest
        {
            BucketName           = _bucket,
            Key                  = key,
            InputStream          = memStream,
            ContentType          = file.ContentType,
            CannedACL            = S3CannedACL.PublicRead,
            DisablePayloadSigning = true,   // required for Cloudflare R2
            AutoCloseStream      = false
        };

        try
        {
            await _s3.PutObjectAsync(request, ct);
            _logger.LogInformation("Uploaded {Key} to R2 bucket {Bucket}", key, _bucket);
            return key;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to upload {Key} to R2 bucket {Bucket}", key, _bucket);
            throw;
        }
    }

    // ── Delete ─────────────────────────────────────────────────────────────

    public async Task DeleteFileAsync(string filePath, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(filePath)) return;
        try
        {
            await _s3.DeleteObjectAsync(_bucket, filePath, ct);
            _logger.LogInformation("Deleted {Key} from R2 bucket {Bucket}", filePath, _bucket);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Failed to delete {Key} from R2 (non-fatal)", filePath);
        }
    }

    // ── Exists ─────────────────────────────────────────────────────────────

    public async Task<bool> FileExistsAsync(string filePath, CancellationToken ct = default)
    {
        try
        {
            await _s3.GetObjectMetadataAsync(_bucket, filePath, ct);
            return true;
        }
        catch (AmazonS3Exception ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return false;
        }
    }

    // ── Public URL ─────────────────────────────────────────────────────────

    /// <summary>
    /// Returns the full public URL for a stored key, e.g.
    /// https://pub-xxxx.r2.dev/videos/abc.mp4
    /// Each path segment is percent-encoded so filenames with spaces,
    /// colons, or other special characters produce a valid URL.
    /// </summary>
    public string GetPublicUrl(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath)) return string.Empty;
        if (filePath.StartsWith("http://") || filePath.StartsWith("https://")) return filePath;

        // Encode each segment individually so slashes (path separators) are preserved
        var encoded = string.Join("/",
            filePath.TrimStart('/').Split('/')
                    .Select(Uri.EscapeDataString));

        return $"{_publicBaseUrl}/{encoded}";
    }
}
