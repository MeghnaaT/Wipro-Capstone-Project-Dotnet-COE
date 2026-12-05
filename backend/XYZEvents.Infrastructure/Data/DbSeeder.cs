using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using XYZEvents.Domain.Common;
using XYZEvents.Domain.Entities;
using XYZEvents.Domain.Enums;

namespace XYZEvents.Infrastructure.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var services = scope.ServiceProvider;

        var logger = services.GetRequiredService<ILoggerFactory>().CreateLogger("DbSeeder");
        var context = services.GetRequiredService<ApplicationDbContext>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole<Guid>>>();
        var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
        var configuration = services.GetRequiredService<IConfiguration>();

        if (context.Database.IsRelational())
        {
            await context.Database.MigrateAsync();
        }
        else
        {
            await context.Database.EnsureCreatedAsync();
        }

        // Seed the 3 required roles
        foreach (var roleName in RoleNames.All)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new IdentityRole<Guid>(roleName));
                logger.LogInformation("Seeded role: {RoleName}", roleName);
            }
        }

        // Seed default event categories if none exist
        if (!await context.EventCategories.AnyAsync())
        {
            var defaultCategories = new[]
            {
                new EventCategory { Name = "Technology", Description = "Tech conferences, hackathons, and developer meetups", IconName = "cpu", IsActive = true },
                new EventCategory { Name = "Business", Description = "Corporate summits, leadership talks, and networking", IconName = "briefcase", IsActive = true },
                new EventCategory { Name = "Workshop", Description = "Hands-on training sessions and skill-building labs", IconName = "wrench", IsActive = true },
                new EventCategory { Name = "Arts & Culture", Description = "Exhibitions, performances, and cultural festivals", IconName = "palette", IsActive = true },
                new EventCategory { Name = "Community", Description = "Social gatherings, charity drives, and town halls", IconName = "users", IsActive = true }
            };

            await context.EventCategories.AddRangeAsync(defaultCategories);
            await context.SaveChangesAsync();
            logger.LogInformation("Seeded {Count} default event categories.", defaultCategories.Length);
        }

        // Securely seed initial Super Admin from User Secrets / Environment Variables
        var adminEmail = configuration["SuperAdmin:Email"]?.Trim().ToLowerInvariant();
        var adminPassword = configuration["SuperAdmin:Password"];

        if (string.IsNullOrWhiteSpace(adminEmail) || string.IsNullOrWhiteSpace(adminPassword))
        {
            logger.LogWarning("SuperAdmin:Email or SuperAdmin:Password is not configured. Skipping initial Super Admin seeding.");
            return;
        }

        var existingAdmin = await userManager.FindByEmailAsync(adminEmail);
        if (existingAdmin is null)
        {
            var adminUser = new ApplicationUser
            {
                Id = Guid.NewGuid(),
                UserName = adminEmail,
                Email = adminEmail,
                FirstName = configuration["SuperAdmin:FirstName"] ?? "System",
                LastName = configuration["SuperAdmin:LastName"] ?? "Administrator",
                Role = UserRole.SuperAdmin,
                IsActive = true,
                EmailConfirmed = true,
                CreatedAt = DateTime.UtcNow
            };

            var createResult = await userManager.CreateAsync(adminUser, adminPassword);
            if (!createResult.Succeeded)
            {
                var errors = string.Join("; ", createResult.Errors.Select(e => e.Description));
                throw new InvalidOperationException($"Failed to seed Super Admin: {errors}");
            }

            await userManager.AddToRoleAsync(adminUser, RoleNames.SuperAdmin);
            logger.LogInformation("Seeded initial Super Admin account for {Email}.", adminEmail);
        }
        else if (!await userManager.IsInRoleAsync(existingAdmin, RoleNames.SuperAdmin))
        {
            await userManager.AddToRoleAsync(existingAdmin, RoleNames.SuperAdmin);
        }
    }
}
