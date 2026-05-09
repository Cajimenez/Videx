using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Videx.Infrastructure.Jobs;

/// <summary>
/// Runs once at startup and ensures the R2 bucket has the correct CORS rules
/// so browsers can load videos (including byte-range requests for seeking).
/// Skipped automatically when the storage provider is not R2.
/// </summary>
public class R2CorsSetupJob : IHostedService
{
    private readonly IConfiguration _config;
    private readonly ILogger<R2CorsSetupJob> _logger;

    public R2CorsSetupJob(IConfiguration config, ILogger<R2CorsSetupJob> logger)
    {
        _config = config;
        _logger = logger;
    }

    public async Task StartAsync(CancellationToken ct)
    {
        // Only run when R2 is the active storage provider
        if (!string.Equals(_config["Storage:Provider"], "R2", StringComparison.OrdinalIgnoreCase))
            return;

        var accountId  = _config["Storage:R2:AccountId"];
        var accessKey  = _config["Storage:R2:AccessKeyId"];
        var secretKey  = _config["Storage:R2:SecretAccessKey"];
        var bucket     = _config["Storage:R2:BucketName"] ?? "videx-media";

        if (string.IsNullOrWhiteSpace(accountId) ||
            string.IsNullOrWhiteSpace(accessKey)  ||
            string.IsNullOrWhiteSpace(secretKey))
        {
            _logger.LogWarning("R2CorsSetupJob: R2 credentials not configured, skipping CORS setup.");
            return;
        }

        try
        {
            var s3Config = new AmazonS3Config
            {
                ServiceURL     = $"https://{accountId}.r2.cloudflarestorage.com",
                ForcePathStyle = true,
                RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED,
                ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED
            };
            var s3 = new AmazonS3Client(new BasicAWSCredentials(accessKey, secretKey), s3Config);

            var corsRule = new CORSRule
            {
                AllowedOrigins = new List<string>
                {
                    "http://localhost:5173",
                    "http://localhost:3000",
                    "http://localhost:8080",
                    "https://videxcr.cajimenez7.workers.dev",
                    "https://videxcr.com",
                    "https://www.videxcr.com"
                },
                // GET + HEAD needed for video playback
                // NOTE: OPTIONS is NOT a valid S3/R2 CORS method — preflight is handled automatically
                AllowedMethods = new List<string> { "GET", "HEAD" },
                // Range header is required for video seeking (byte-range requests)
                AllowedHeaders = new List<string> { "*" },
                ExposeHeaders  = new List<string> { "Content-Length", "Content-Range", "Accept-Ranges" },
                MaxAgeSeconds  = 86400   // 24 h — browser caches preflight response
            };

            await s3.PutCORSConfigurationAsync(new PutCORSConfigurationRequest
            {
                BucketName = bucket,
                Configuration = new CORSConfiguration
                {
                    Rules = new List<CORSRule> { corsRule }
                }
            }, ct);

            _logger.LogInformation("R2CorsSetupJob: CORS configured successfully on bucket '{Bucket}'.", bucket);
        }
        catch (Exception ex)
        {
            // Non-fatal — log and continue. Videos may still play if CORS was
            // previously configured, or if the bucket has public access enabled.
            _logger.LogWarning(ex, "R2CorsSetupJob: Failed to configure CORS on R2 bucket '{Bucket}'.", bucket);
        }
    }

    public Task StopAsync(CancellationToken ct) => Task.CompletedTask;
}
