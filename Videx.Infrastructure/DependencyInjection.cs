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
            options.UseSqlServer(config.GetConnectionString("DefaultConnection")));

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
        services.AddScoped<IVideoService, VideoService>();
        services.AddScoped<ISubscriptionService, SubscriptionService>();
        services.AddScoped<IFileStorageService, LocalFileStorageService>();
        services.AddScoped<ICommentService, CommentService>();
        services.AddScoped<IUserProfileService, UserProfileService>();
        services.AddScoped<IEmailService, SmtpEmailService>();

        // HttpClient factories
        services.AddHttpClient("PayPal");

        // Payment services
        services.AddScoped<IPaymentService, PayPalPaymentService>();
        services.AddScoped<IPaymentServiceFactory, PaymentServiceFactory>();

        // Memory cache for refresh tokens
        services.AddMemoryCache();

        // Background jobs
        services.AddHostedService<SubscriptionExpirationJob>();

        return services;
    }
}
