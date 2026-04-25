using Microsoft.AspNetCore.Identity;
using Videx.Domain.Entities;
using Videx.Domain.Enums;
using Videx.Infrastructure.Data;
using Microsoft.EntityFrameworkCore;

namespace Videx.API;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        var logger = services.GetRequiredService<ILogger<Program>>();
        try
        {
            var context = services.GetRequiredService<ApplicationDbContext>();
            // MigrateAsync only applies to relational databases (skip for InMemory in tests)
            if (context.Database.IsRelational())
                await context.Database.MigrateAsync();
            else
                await context.Database.EnsureCreatedAsync();

            var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
            var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

            // Seed roles
            string[] roles = { UserRole.Admin, UserRole.BusinessOwner, UserRole.Client };
            foreach (var role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                    await roleManager.CreateAsync(new IdentityRole(role));
            }

            // Seed admin user
            const string adminEmail = "admin@videx.com";
            if (await userManager.FindByEmailAsync(adminEmail) == null)
            {
                var admin = new ApplicationUser
                {
                    UserName = adminEmail,
                    Email = adminEmail,
                    FirstName = "Videx",
                    LastName = "Admin",
                    Role = UserRole.Admin,
                    EmailConfirmed = true
                };
                await userManager.CreateAsync(admin, "Admin@Videx123!");
                await userManager.AddToRoleAsync(admin, UserRole.Admin);
                logger.LogInformation("Admin user seeded.");
            }
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error seeding database.");
        }
    }
}
