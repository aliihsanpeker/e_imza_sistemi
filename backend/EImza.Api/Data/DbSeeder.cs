using EImza.Api.Auth;
using EImza.Api.Data.Entities;
using EImza.Core.Crypto;
using Microsoft.EntityFrameworkCore;

namespace EImza.Api.Data;

/// <summary>
/// Uygulama açılışında migration'ları uygular ve hiç süper admin yoksa başlangıç
/// süper admin hesabını oluşturur. Kök CA sunucuda ÜRETİLMEZ (masaüstünde, admin tarafından).
/// </summary>
public static class DbSeeder
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<EImzaDbContext>();
        var config = scope.ServiceProvider.GetRequiredService<IConfiguration>().GetSection("Seed");

        // İlişkisel sağlayıcıda migration uygula; test (InMemory) için şemayı oluştur.
        if (db.Database.IsRelational())
            await db.Database.MigrateAsync();
        else
            await db.Database.EnsureCreatedAsync();

        // Zaten bir süper admin varsa dokunma.
        if (await db.Users.AnyAsync(u => u.Role == Roles.SuperAdmin))
            return;

        // Eski kurulumdan kalma bir admin varsa onu süper admine yükselt (tek üst yetkili).
        var existingAdmin = await db.Users.FirstOrDefaultAsync(u => u.Role == Roles.Admin);
        if (existingAdmin is not null)
        {
            existingAdmin.Role = Roles.SuperAdmin;
            await db.SaveChangesAsync();
            return;
        }

        // Hiç yönetici yoksa başlangıç süper adminini oluştur.
        db.Users.Add(new User
        {
            Id = Guid.NewGuid(),
            FullName = "Sistem Yöneticisi",
            Identifier = "admin",
            Email = string.Empty,
            Role = Roles.SuperAdmin,
            Username = config["AdminUsername"] ?? "admin",
            PasswordHash = PasswordHasher.Hash(config["AdminTempPassword"] ?? "degistir-beni-123"),
            Status = "active",
            MustChangePassword = true,
            CreatedAt = DateTimeOffset.UtcNow,
        });
        await db.SaveChangesAsync();
    }
}
