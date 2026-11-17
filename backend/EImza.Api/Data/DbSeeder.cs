using EImza.Api.Data.Entities;
using EImza.Core.Crypto;
using Microsoft.EntityFrameworkCore;

namespace EImza.Api.Data;

/// <summary>
/// Uygulama açılışında migration'ları uygular ve hiç admin yoksa başlangıç
/// admin hesabını oluşturur. Kök CA sunucuda ÜRETİLMEZ (masaüstünde, admin tarafından).
/// </summary>
public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<EImzaDbContext>();
        var config = scope.ServiceProvider.GetRequiredService<IConfiguration>().GetSection("Seed");

        await db.Database.MigrateAsync();

        if (await db.Users.AnyAsync(u => u.Role == "admin"))
            return;

        db.Users.Add(new User
        {
            Id = Guid.NewGuid(),
            FullName = "Sistem Yöneticisi",
            Identifier = "admin",
            Email = string.Empty,
            Role = "admin",
            Username = config["AdminUsername"] ?? "admin",
            PasswordHash = PasswordHasher.Hash(config["AdminTempPassword"] ?? "degistir-beni-123"),
            Status = "active",
            MustChangePassword = true,
            CreatedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();
    }
}
