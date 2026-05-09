using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Videx.Domain.Entities;
using Videx.Domain.Enums;
using Videx.Infrastructure.Data;

namespace Videx.API;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        logger.LogInformation("DatabaseSeeder: starting.");
        try
        {
            var context     = services.GetRequiredService<ApplicationDbContext>();
            var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

            // ── Migrations ────────────────────────────────────────────────────
            logger.LogInformation("DatabaseSeeder: applying migrations...");
            await context.Database.MigrateAsync();
            logger.LogInformation("DatabaseSeeder: migrations complete.");

            // ── Roles ─────────────────────────────────────────────────────────
            string[] roles = { UserRole.Admin, UserRole.BusinessOwner, UserRole.Client };
            foreach (var role in roles)
                if (!await roleManager.RoleExistsAsync(role))
                    await roleManager.CreateAsync(new IdentityRole(role));

            // ── Videx admin ───────────────────────────────────────────────────
            const string adminEmail = "admin@videx.com";
            if (await userManager.FindByEmailAsync(adminEmail) == null)
            {
                var admin = new ApplicationUser
                {
                    UserName       = adminEmail,
                    Email          = adminEmail,
                    FirstName      = "Videx",
                    LastName       = "Admin",
                    Role           = UserRole.Admin,
                    EmailConfirmed = true
                };
                await userManager.CreateAsync(admin, "Admin@Videx123!");
                await userManager.AddToRoleAsync(admin, UserRole.Admin);
                logger.LogInformation("Admin user seeded.");
            }

            // ── WSPORT business owner ─────────────────────────────────────────
            const string wsportEmail = "soporte@ocsolutionscr.com";
            var wsportOwner = await userManager.FindByEmailAsync(wsportEmail);
            if (wsportOwner == null)
            {
                wsportOwner = new ApplicationUser
                {
                    UserName       = wsportEmail,
                    Email          = wsportEmail,
                    FirstName      = "Daniel",
                    LastName       = "Otero Castro",
                    Role           = UserRole.BusinessOwner,
                    EmailConfirmed = true
                };
                var result = await userManager.CreateAsync(wsportOwner, "Admin1470#");
                if (result.Succeeded)
                {
                    await userManager.AddToRoleAsync(wsportOwner, UserRole.BusinessOwner);
                    logger.LogInformation("WSPORT owner seeded: {Email}", wsportEmail);
                }
                else
                {
                    logger.LogError("Failed to create WSPORT owner: {Errors}",
                        string.Join(", ", result.Errors.Select(e => e.Description)));
                    return;
                }
            }

            // ── WSPORT business ───────────────────────────────────────────────
            var wsport = await context.Businesses
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(b => b.OwnerId == wsportOwner.Id);

            if (wsport == null)
            {
                wsport = new Business
                {
                    Name           = "WSPORT",
                    Description    = "WSPORT - Deportes y actividades",
                    Category       = "Sports",
                    OwnerId        = wsportOwner.Id,
                    IsActive       = true,
                    IsVerified     = true,
                    TrialStartDate = DateTime.UtcNow,
                    TrialEndsAt    = DateTime.UtcNow.AddYears(1)
                };
                context.Businesses.Add(wsport);
                await context.SaveChangesAsync();
                logger.LogInformation("WSPORT business seeded (Id={Id})", wsport.Id);
            }

            // ── Heredia store location ─────────────────────────────────────────
            var heredia = await context.StoreLocations
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(s => s.BusinessId == wsport.Id && s.Name == "Heredia");

            if (heredia == null)
            {
                heredia = new StoreLocation
                {
                    Name       = "Heredia",
                    Address    = "Heredia, Costa Rica",
                    City       = "Heredia",
                    State      = "Heredia",
                    Country    = "Costa Rica",
                    BusinessId = wsport.Id,
                    IsActive   = true
                };
                context.StoreLocations.Add(heredia);
                await context.SaveChangesAsync();
                logger.LogInformation("Heredia location seeded (Id={Id})", heredia.Id);
            }

            // ── Camara 1 zone ─────────────────────────────────────────────────
            var camara1 = await context.Zones
                .IgnoreQueryFilters()
                .FirstOrDefaultAsync(z => z.StoreLocationId == heredia.Id && z.Name == "Camara 1");

            if (camara1 == null)
            {
                camara1 = new Zone
                {
                    Name            = "Camara 1",
                    Description     = "Cámara 1 - Heredia",
                    StoreLocationId = heredia.Id
                };
                context.Zones.Add(camara1);
                await context.SaveChangesAsync();
                logger.LogInformation("Camara 1 zone seeded (Id={Id})", camara1.Id);
            }

            // ── R2 videos ─────────────────────────────────────────────────────
            await SeedVideosFromR2Async(services, context, wsport, heredia, camara1, logger);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error seeding database.");
        }
    }

    // ── R2 video import ───────────────────────────────────────────────────────

    private static async Task SeedVideosFromR2Async(
        IServiceProvider     services,
        ApplicationDbContext context,
        Business             business,
        StoreLocation        location,
        Zone                 zone,
        ILogger              logger)
    {
        var config    = services.GetRequiredService<IConfiguration>();
        var accountId = config["Storage:R2:AccountId"];
        var accessKey = config["Storage:R2:AccessKeyId"];
        var secretKey = config["Storage:R2:SecretAccessKey"];
        var bucket    = config["Storage:R2:BucketName"] ?? "videx-media";

        if (string.IsNullOrWhiteSpace(accountId) ||
            string.IsNullOrWhiteSpace(accessKey)  ||
            string.IsNullOrWhiteSpace(secretKey))
        {
            logger.LogWarning("R2 credentials not configured — skipping video seed.");
            return;
        }

        var s3Config = new AmazonS3Config
        {
            ServiceURL                 = $"https://{accountId}.r2.cloudflarestorage.com",
            ForcePathStyle             = true,
            RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED,
            ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED
        };
        using var s3 = new AmazonS3Client(new BasicAWSCredentials(accessKey, secretKey), s3Config);

        // Collect paths already registered so we skip duplicates
        var existingPaths = await context.Videos
            .IgnoreQueryFilters()
            .Where(v => v.BusinessId == business.Id)
            .Select(v => v.StoragePath)
            .ToHashSetAsync();

        string? continuationToken = null;
        var     seeded            = 0;

        do
        {
            var response = await s3.ListObjectsV2Async(new ListObjectsV2Request
            {
                BucketName        = bucket,
                ContinuationToken = continuationToken
            });

            foreach (var obj in response.S3Objects)
            {
                var key = obj.Key;

                // Only process MP4 files not already registered
                if (!key.EndsWith(".mp4", StringComparison.OrdinalIgnoreCase)) continue;
                if (existingPaths.Contains(key)) continue;

                var fileName   = Path.GetFileName(key);
                var title      = ParseVideoTitle(fileName);
                var recordedAt = ParseRecordedAt(fileName);

                context.Videos.Add(new Video
                {
                    Title           = title,
                    FileName        = fileName,
                    StoragePath     = key,
                    FileSizeBytes   = obj.Size,
                    DurationSeconds = 0,
                    ContentType     = "video/mp4",
                    RecordedAt      = recordedAt,
                    Status          = VideoStatus.Active,
                    BusinessId      = business.Id,
                    StoreLocationId = location.Id,
                    ZoneId          = zone.Id
                });

                existingPaths.Add(key);
                seeded++;
            }

            // Save in batches to avoid large transactions
            if (seeded > 0)
            {
                await context.SaveChangesAsync();
                logger.LogInformation("Seeded {Count} videos from R2 so far.", seeded);
            }

            continuationToken = response.NextContinuationToken;
        }
        while (continuationToken != null);

        logger.LogInformation("R2 video seed complete — {Total} videos registered.", seeded);
    }

    /// <summary>
    /// cam1_2026-05-08_17-05-00.mp4  →  "Cámara 1 - 2026-05-08 17:05:00"
    /// </summary>
    private static string ParseVideoTitle(string fileName)
    {
        var name  = Path.GetFileNameWithoutExtension(fileName);
        var parts = name.Split('_');

        if (parts.Length >= 3 &&
            parts[0].StartsWith("cam", StringComparison.OrdinalIgnoreCase) &&
            int.TryParse(parts[0][3..], out var camNum))
        {
            var timePart = parts[2].Replace('-', ':');
            return $"Cámara {camNum} - {parts[1]} {timePart}";
        }

        return name; // fallback: raw name without extension
    }

    /// <summary>
    /// cam1_2026-05-08_17-05-00.mp4  →  2026-05-08 17:05:00 UTC
    /// </summary>
    private static DateTime ParseRecordedAt(string fileName)
    {
        var name  = Path.GetFileNameWithoutExtension(fileName);
        var parts = name.Split('_');

        if (parts.Length >= 3)
        {
            var timeStr = parts[2].Replace('-', ':');
            if (DateTime.TryParse($"{parts[1]} {timeStr}", out var dt))
                return DateTime.SpecifyKind(dt, DateTimeKind.Utc);
        }

        return DateTime.UtcNow;
    }
}
