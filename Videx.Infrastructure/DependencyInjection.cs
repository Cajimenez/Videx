using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Videx.Application.Interfaces.Services;
using Videx.Domain.Entities;
using Videx.Domain.Interfaces;
using Videx.Infrastructure.Data;
using Videx.Infrastructure.Jobs;
using Videx.Infrastructure.Repositories;
using Videx.Infrastructure.Services;


namespace Videx.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration config)
    {
        // Database
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseNpgsql(
                config.GetConnectionString("DefaultConnection"),
                npgsql => npgsql
                    .EnableRetryOnFailure(
                        maxRetryCount: 5,
                        maxRetryDelay: TimeSpan.FromSeconds(15),
                        errorCodesToAdd: null)
                    .UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)));

        // Identity
        services.AddIdentity<ApplicationUser, IdentityRole>(options =>
        {
            options.Password.RequiredLength = 8;
            options.Password.RequireNonAlphanumeric = false;
            options.Password.RequireUppercase = true;
            options.Password.RequireLowercase = true;
            options.Password.RequireDigit = true;
            options.User.RequireUniqueEmail = true;
        })
        .AddEntityFrameworkStores<ApplicationDbContext>()
        .AddDefaultTokenProviders();

        // Repositories
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // Services
        services.AddScoped<JwtTokenService>();
        services.AddScoped<IAuthService, AuthService>();
        services.AddScoped<IBusinessService, BusinessService>();
        services.AddScoped<IStoreLocationService, StoreLocationService>();
        services.AddScoped<IZoneService, ZoneService>();
        services.AddScoped<IVideoService, VideoService>();
        services.AddScoped<ISubscriptionService, SubscriptionService>();
        // Storage — switch via Storage:Provider in config ("Local" | "R2" | "AzureBlob")
        var storageProvider = config["Storage:Provider"] ?? "Local";
        switch (storageProvider.ToUpperInvariant())
        {
            case "R2":
                services.AddScoped<IFileStorageService, R2StorageService>();
                break;
            case "AZUREBLOB":
                services.AddScoped<IFileStorageService, AzureBlobStorageService>();
                break;
            default:
                services.AddScoped<IFileStorageService, LocalFileStorageService>();
                break;
        }
        services.AddScoped<IFfmpegService, FfmpegService>();
        services.AddScoped<ICommentService, CommentService>();
        services.AddScoped<IUserProfileService, UserProfileService>();
        services.AddSingleton<IOcsMockService, OcsMockService>();
        // Email — use Resend HTTP API when host is smtp.resend.com, otherwise standard SMTP
        var smtpHost = config["Email:Smtp:Host"] ?? string.Empty;
        if (smtpHost.Contains("resend.com", StringComparison.OrdinalIgnoreCase))
            services.AddScoped<IEmailService, ResendEmailService>();
        else
            services.AddScoped<IEmailService, SmtpEmailService>();

        // HttpClient factories
        services.AddHttpClient("Resend");
        services.AddHttpClient("PayPal");
        services.AddHttpClient("OcSolutions", client =>
        {
            var baseUrl = config["OcSolutions:BaseUrl"] ?? "https://api.videx.ocsolutionscr.com";
            var apiKey  = config["OcSolutions:ApiKey"] ?? string.Empty;
            client.BaseAddress = new Uri(baseUrl.TrimEnd('/') + "/");
            client.DefaultRequestHeaders.Add("x-api-key", apiKey);
            client.Timeout = TimeSpan.FromSeconds(10);
        });

        // Payment services — PayPal is active; Tilopay and 2Checkout are implemented but
        // kept on hold until the credit-card payment feature is ready to launch.
        // To activate: uncomment the lines below and add the provider credentials to Railway.
        services.AddScoped<IPaymentService, PayPalPaymentService>();
        // services.AddScoped<IPaymentService, TwoCheckoutPaymentService>();  // on hold
        // services.AddScoped<IPaymentService, TilopayPaymentService>();      // on hold
        services.AddScoped<IPaymentServiceFactory, PaymentServiceFactory>();

        // Memory cache for refresh tokens
        services.AddMemoryCache();

        // Background jobs
        services.AddHostedService<SubscriptionExpirationJob>();
        // TilopayRecurringBillingJob — on hold until Tilopay is activated
        // services.AddHostedService<TilopayRecurringBillingJob>();
        // R2CorsSetupJob removed — CORS is configured statically in the Cloudflare dashboard

        return services;
    }
}
