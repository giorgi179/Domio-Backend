using Microsoft.EntityFrameworkCore;
using ProjectChveniTema.Enums.UserEnums;
using ProjectChveniTema.Models;

namespace ProjectChveniTema.Data;

public static class DbSeeder
{
    public static async Task SeedAdminAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<DataBase>();
        var configuration = scope.ServiceProvider.GetRequiredService<IConfiguration>();

        var email = (configuration["SeedAdmin:Email"] ?? configuration["Admin:Email"])
            ?.Trim().ToLowerInvariant();
        var passwordHash = configuration["SeedAdmin:PasswordHash"];
        var password = configuration["SeedAdmin:Password"] ?? configuration["Admin:Password"];

        if (string.IsNullOrWhiteSpace(email)
            || (string.IsNullOrWhiteSpace(passwordHash) && string.IsNullOrWhiteSpace(password)))
        {
            var loggerFactory = scope.ServiceProvider.GetRequiredService<ILoggerFactory>();
            var logger = loggerFactory.CreateLogger(nameof(DbSeeder));
            logger.LogWarning("Admin seeding skipped: configure SeedAdmin:Email and either SeedAdmin:PasswordHash or Admin:Password in User Secrets.");
            return;
        }

        if (!string.IsNullOrWhiteSpace(passwordHash)
            && (passwordHash.Length != 60
                || !(passwordHash.StartsWith("$2a$") || passwordHash.StartsWith("$2b$") || passwordHash.StartsWith("$2y$"))))
            throw new InvalidOperationException("SeedAdmin:PasswordHash must be a valid BCrypt hash.");

        var admin = await db.Users.FirstOrDefaultAsync(user => user.Email == email && !user.IsDeleted);
        if (admin == null)
        {
            admin = new User
            {
                FirstName = "Admin",
                Email = email,
                Role = UserEnum.Admin,
                IsActive = true,
                IsVerified = true
            };
            db.Users.Add(admin);
        }
        else
        {
            admin.Role = UserEnum.Admin;
            admin.IsActive = true;
            admin.IsVerified = true;
            admin.UpdatedAt = DateTime.UtcNow;
        }

        if (!string.IsNullOrWhiteSpace(passwordHash))
            admin.SetPasswordHash(passwordHash);
        else
            admin.SetPassword(password!);

        await db.SaveChangesAsync();
    }
}