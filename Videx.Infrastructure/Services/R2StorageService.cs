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

    // ── Key normalisation ──────────────────────────────────────────────────

    /// <summary>
    /// Converts any stored path value into a bare R2 object key.
    ///
    /// Some older video records were registered with the full public URL
    /// (e.g. "https://pub-xxx.r2.dev/videos/biz/cam1/file.mp4") instead
    /// of just the key ("videos/biz/cam1/file.mp4").  This method handles
    /// both forms so every S3 call works regardless of how the path was stored.
    /// </summary>
    private string ToKey(string path)
    {
        if (string.IsNullOrWhiteSpace(path)) return path;

        // Strip the public base URL prefix if present
        if (!string.IsNullOrWhiteSpace(_publicBaseUrl) &&
            path.StartsWith(_publicBaseUrl, StringComparison.OrdinalIgnoreCase))
        {
            path = path[_publicBaseUrl.Length..];
        }

        // Strip any scheme + host for other absolute URLs (defensive catch-all)
        if (path.StartsWith("http://", StringComparison.OrdinalIgnoreCase) ||
            path.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
        {
            var uri = new Uri(path);
            path = uri.AbsolutePath;
        }

        return path.TrimStart('/');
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
        var key = ToKey(filePath);
        try
        {
            await _s3.DeleteObjectAsync(_bucket, key, ct);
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
            await _s3.GetObjectMetadataAsync(_bucket, ToKey(filePath), ct);
            return true;
        }
        catch (AmazonS3Exception ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return false;
        }
    }

    // ── Authenticated stream (proxy) ───────────────────────────────────────

    /// <summary>
    /// Fetches the file directly from R2 using S3 credentials so the caller
    /// can proxy it to the browser.  Supports byte-range requests (video seeking).
    /// </summary>
    public async Task<Application.Interfaces.Services.StorageStreamResult?> GetFileStreamAsync(
        string filePath, string? rangeHeader, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(filePath)) return null;

        var key = ToKey(filePath);

        try
        {
            var request = new GetObjectRequest
            {
                BucketName = _bucket,
                Key        = key
            };

            // Parse Range header: "bytes=start-end"  (end may be omitted → open range)
            long? rangeStart = null, rangeEnd = null;
            if (!string.IsNullOrWhiteSpace(rangeHeader) &&
                rangeHeader.StartsWith("bytes=", StringComparison.OrdinalIgnoreCase))
            {
                var parts = rangeHeader[6..].Split('-');
                if (parts.Length == 2)
                {
                    if (long.TryParse(parts[0], out var s)) rangeStart = s;
                    if (long.TryParse(parts[1], out var e)) rangeEnd   = e;
                }
            }

            // Only set ByteRange when we have a meaningful range — skip "bytes=0-" (full file)
            // and any open-ended range starting from 0 to avoid confusing R2 with MaxValue.
            var isOpenFromZero = rangeStart is 0 or null && rangeEnd is null;
            if (!isOpenFromZero && (rangeStart.HasValue || rangeEnd.HasValue))
                request.ByteRange = new ByteRange(rangeStart ?? 0, rangeEnd!.Value);

            var response = await _s3.GetObjectAsync(request, ct);

            // Determine actual range values from response headers
            var totalLength  = response.ContentLength;
            var contentType  = response.Headers.ContentType ?? "video/mp4";
            var isPartial    = response.HttpStatusCode == System.Net.HttpStatusCode.PartialContent;
            long start       = 0;
            long end         = totalLength - 1;

            if (isPartial && response.Headers["Content-Range"] is { } cr)
            {
                // Content-Range: bytes start-end/total
                var rangePart = cr.Replace("bytes ", "").Split('/');
                if (rangePart.Length == 2)
                {
                    var se = rangePart[0].Split('-');
                    if (se.Length == 2)
                    {
                        long.TryParse(se[0], out start);
                        long.TryParse(se[1], out end);
                    }
                    if (long.TryParse(rangePart[1], out var total)) totalLength = total;
                }
            }

            return new Application.Interfaces.Services.StorageStreamResult(
                response.ResponseStream,
                contentType,
                isPartial ? (end - start + 1) : totalLength,
                isPartial,
                start,
                end,
                totalLength);
        }
        catch (AmazonS3Exception ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    // ── Presigned URL ──────────────────────────────────────────────────────────

    /// <summary>
    /// Returns a short-lived signed URL for direct access to the stored file.
    /// FFmpeg and ffprobe use this to fetch the file directly from R2 so they
    /// can seek into non-faststart MP4 files via HTTP Range requests.
    /// </summary>
    public Task<string> GetPresignedUrlAsync(string filePath, TimeSpan? expiry = null, CancellationToken ct = default)
    {
        var request = new GetPreSignedUrlRequest
        {
            BucketName = _bucket,
            Key        = ToKey(filePath),
            Expires    = DateTime.UtcNow.Add(expiry ?? TimeSpan.FromMinutes(15)),
            Verb       = HttpVerb.GET
        };
        return Task.FromResult(_s3.GetPreSignedURL(request));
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
