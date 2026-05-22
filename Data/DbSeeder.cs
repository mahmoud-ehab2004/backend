using Microsoft.EntityFrameworkCore;
using UniLMS.API.Models.Entities;

namespace UniLMS.API.Data;

public static class DbSeeder
{
    /// <summary>
    /// Seeds a default admin user if none exists.
    /// Call this after database migration.
    /// </summary>
    public static async Task SeedAsync(AppDbContext db, IConfiguration config)
    {
        // Only seed if no admin exists
        if (await db.Users.AnyAsync(u => u.Role == UserRole.Admin))
            return;

        var adminEmail = config["Seed:AdminEmail"] ?? "admin@unilms.com";
        var adminPassword = config["Seed:AdminPassword"] ?? "Admin@123456";

        var admin = new User
        {
            Name = "System Admin",
            Email = adminEmail.ToLower(),
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(adminPassword),
            Role = UserRole.Admin
        };

        db.Users.Add(admin);
        await db.SaveChangesAsync();

        Console.WriteLine($"[Seeder] Default admin created: {adminEmail}");
    }
}
