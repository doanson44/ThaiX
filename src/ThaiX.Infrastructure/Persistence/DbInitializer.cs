using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MySqlConnector;
using System.Security.Claims;
using ThaiX.Application.Common.Constants;
using ThaiX.Infrastructure.Configuration;
using ThaiX.Infrastructure.Identity;

namespace ThaiX.Infrastructure.Persistence;

public static class DbInitializer
{
    public static async Task InitializeAsync(IServiceProvider serviceProvider)
    {
        using var scope = serviceProvider.CreateScope();
        var services = scope.ServiceProvider;
        var logger = services.GetRequiredService<ILogger<ApplicationDbContext>>();

        try
        {
            var context = services.GetRequiredService<ApplicationDbContext>();
            var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();
            var roleManager = services.GetRequiredService<RoleManager<ApplicationRole>>();
            var seedSettings = services.GetRequiredService<IOptions<SeedSettings>>().Value;

            // Ensure MariaDB compatibility for collations
            await EnsureMariaDbCollationCompatAsync(context, logger);
            await EnsureDatabaseDefaultCollationAsync(context, logger);

            // Apply pending migrations
            logger.LogInformation("Applying database migrations...");
            await context.Database.MigrateAsync();
            logger.LogInformation("Database migrations applied successfully");

            // Seed roles
            await SeedRolesAsync(roleManager, logger);

            // Seed admin user with permissions
            await SeedAdminUserAsync(userManager, seedSettings, logger);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "An error occurred while initializing the database");
            throw;
        }
    }

    private static async Task SeedRolesAsync(RoleManager<ApplicationRole> roleManager, ILogger logger)
    {
        var roles = new[] { "Admin", "User-Manager", "Viewer" };

        foreach (var roleName in roles)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                logger.LogInformation("Creating {Role} role...", roleName);
                var result = await roleManager.CreateAsync(new ApplicationRole
                {
                    Id = Guid.NewGuid(),
                    Name = roleName,
                    NormalizedName = roleName.ToUpperInvariant()
                });

                if (result.Succeeded)
                {
                    logger.LogInformation("{Role} role created successfully", roleName);
                }
                else
                {
                    logger.LogError("Failed to create {Role} role: {Errors}", roleName,
                        string.Join(", ", result.Errors.Select(e => e.Description)));
                }
            }
        }
    }

    private static async Task SeedAdminUserAsync(
        UserManager<ApplicationUser> userManager,
        SeedSettings settings,
        ILogger logger)
    {
        var adminEmail = settings.AdminEmail;
        var username = settings.AdminUsername;
        var adminPassword = settings.AdminPassword;

        var adminUser = await userManager.FindByEmailAsync(adminEmail);

        if (adminUser == null)
        {
            logger.LogInformation("Creating admin user...");
            adminUser = new ApplicationUser
            {
                Id = Guid.NewGuid(),
                UserName = username,
                Email = adminEmail,
                EmailConfirmed = true,
                SecurityStamp = Guid.NewGuid().ToString()
            };

            var result = await userManager.CreateAsync(adminUser, adminPassword);

            if (!result.Succeeded)
            {
                logger.LogError("Failed to create admin user: {Errors}",
                    string.Join(", ", result.Errors.Select(e => e.Description)));
                throw new InvalidOperationException(
                    $"Failed to create admin user: {string.Join(", ", result.Errors.Select(e => e.Description))}");
            }

            logger.LogInformation("Admin user created successfully");
        }
        else
        {
            logger.LogInformation("Admin user already exists");
        }

        // Ensure the configured admin account always has the Admin role.
        if (!await userManager.IsInRoleAsync(adminUser, "Admin"))
        {
            var roleResult = await userManager.AddToRoleAsync(adminUser, "Admin");
            if (!roleResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Failed to assign Admin role: {string.Join(", ", roleResult.Errors.Select(e => e.Description))}");
            }

            logger.LogInformation("Admin user assigned to Admin role");
        }

        // Synchronize all current system permissions for both new and existing admin accounts.
        var allPermissions = Domain.Common.Constants.Permissions.GetAdminPermissions();
        var existingClaims = await userManager.GetClaimsAsync(adminUser);
        var existingPermissions = existingClaims
            .Where(c => c.Type == ClaimTypeConstants.Permission)
            .Select(c => c.Value)
            .ToHashSet(StringComparer.Ordinal);

        var missingPermissions = allPermissions
            .Where(permission => !existingPermissions.Contains(permission))
            .Select(permission => new Claim(ClaimTypeConstants.Permission, permission))
            .ToList();

        if (missingPermissions.Count > 0)
        {
            var claimsResult = await userManager.AddClaimsAsync(adminUser, missingPermissions);
            if (!claimsResult.Succeeded)
            {
                throw new InvalidOperationException(
                    $"Failed to synchronize admin permissions: {string.Join(", ", claimsResult.Errors.Select(e => e.Description))}");
            }

            logger.LogInformation(
                "Added {Count} missing permissions to admin user",
                missingPermissions.Count);
        }

        logger.LogInformation(
            "Admin user permission synchronization completed ({Count} permissions)",
            allPermissions.Count);
    }

    // MariaDB 10.10+ returns NULL for uca1400_* collations (MDEV-27009), which crashes
    // MySql.EntityFrameworkCore's connection-open character-set load (InvalidCastException).
    // MySqlConnector is unaffected, so use it to set the compat flag before the Oracle
    // provider opens its first connection. Best-effort: missing SUPER privilege just logs.
    private static async Task EnsureMariaDbCollationCompatAsync(ApplicationDbContext context, ILogger logger)
    {
        var connectionString = context.Database.GetConnectionString();
        if (string.IsNullOrEmpty(connectionString)) return;

        try
        {
            await using var connection = new MySqlConnection(connectionString);
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = "SET GLOBAL old_mode = 'UTF8_IS_UTF8MB3,NO_NULL_COLLATION_IDS';";
            await command.ExecuteNonQueryAsync();
            logger.LogInformation("MariaDB old_mode compatibility flag applied");
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not apply MariaDB old_mode compatibility flag; continuing");
        }
    }

    // New tables inherit the database default collation; a mismatch with existing
    // utf8mb4_unicode_ci key columns makes CREATE TABLE ... FOREIGN KEY fail (errno 150).
    private static async Task EnsureDatabaseDefaultCollationAsync(ApplicationDbContext context, ILogger logger)
    {
        const string expected = "utf8mb4_unicode_ci";
        var connectionString = context.Database.GetConnectionString();
        if (string.IsNullOrEmpty(connectionString)) return;

        try
        {
            await using var connection = new MySqlConnection(connectionString);
            await connection.OpenAsync();
            await using var command = connection.CreateCommand();
            command.CommandText = "SELECT DEFAULT_COLLATION_NAME FROM information_schema.SCHEMATA WHERE SCHEMA_NAME = DATABASE()";
            var current = (string?)await command.ExecuteScalarAsync();
            if (string.Equals(current, expected, StringComparison.OrdinalIgnoreCase)) return;

            command.CommandText = $"ALTER DATABASE `{connection.Database.Replace("`", "``")}` CHARACTER SET utf8mb4 COLLATE {expected}";
            await command.ExecuteNonQueryAsync();
            logger.LogInformation("Database default collation changed from {Current} to {Expected}", current, expected);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Could not align database default collation; continuing");
        }
    }
}