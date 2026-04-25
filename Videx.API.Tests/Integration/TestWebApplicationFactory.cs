using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Videx.Infrastructure.Data;

namespace Videx.API.Tests.Integration;

/// <summary>
/// Custom WebApplicationFactory for integration tests.
///
/// EF Core 9 registers both DbContextOptions AND IDbContextOptionsConfiguration services
/// when AddDbContext is called. To fully replace the SQL Server provider with InMemory,
/// BOTH must be removed before re-registering with InMemory.
/// </summary>
public class TestWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _dbName = $"VidexTestDb_{Guid.NewGuid():N}";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");

        builder.ConfigureServices(services =>
        {
            // Step 1: Remove DbContextOptions<ApplicationDbContext>
            var optionsDescriptor = services.SingleOrDefault(
                d => d.ServiceType == typeof(DbContextOptions<ApplicationDbContext>));
            if (optionsDescriptor != null)
                services.Remove(optionsDescriptor);

            // Step 2: Remove IDbContextOptionsConfiguration<ApplicationDbContext> — this is the
            // service that EF Core 9 uses to store the provider configuration (UseSqlServer).
            // Without removing it, the SqlServer configuration is applied on top of InMemory.
            var configServiceType = services
                .Select(d => d.ServiceType)
                .FirstOrDefault(t =>
                    t.IsGenericType &&
                    t.GetGenericTypeDefinition().Name.Contains("IDbContextOptionsConfiguration") &&
                    t.GetGenericArguments().Length == 1 &&
                    t.GetGenericArguments()[0] == typeof(ApplicationDbContext));

            if (configServiceType != null)
            {
                var configDescriptors = services
                    .Where(d => d.ServiceType == configServiceType)
                    .ToList();
                foreach (var d in configDescriptors)
                    services.Remove(d);
            }

            // Step 3: Register the ApplicationDbContext with InMemory database
            services.AddDbContext<ApplicationDbContext>(options =>
            {
                options.UseInMemoryDatabase(_dbName);
            });
        });
    }

    protected override IHost CreateHost(IHostBuilder builder)
    {
        var host = base.CreateHost(builder);

        // Initialize the schema (EnsureCreated works with InMemory)
        using var scope = host.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        db.Database.EnsureCreated();

        return host;
    }
}
