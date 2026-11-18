using EImza.Api.Data;
using EImza.Api.Data.Entities;
using EImza.Api.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace EImza.Api.Tests;

/// <summary>
/// API'yi PostgreSQL yerine EF Core InMemory ile ayağa kaldırır. Her fabrika örneği
/// kendi izole veritabanını kullanır; açılışta DbSeeder süper admini oluşturur.
/// </summary>
public class CustomWebAppFactory : WebApplicationFactory<Program>
{
    private readonly string _dbName = "eimza-tests-" + Guid.NewGuid();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development"); // HTTPS yönlendirmesini kapat
        builder.UseSetting("Backup:Enabled", "false"); // testte pg_dump çalışmasın

        builder.ConfigureServices(services =>
        {
            // Npgsql DbContext kaydını ve ilgili seçenekleri kaldır.
            var toRemove = services.Where(d =>
                (d.ServiceType.FullName?.Contains("DbContextOptions") ?? false) ||
                d.ServiceType == typeof(EImzaDbContext)).ToList();
            foreach (var d in toRemove) services.Remove(d);

            services.AddDbContext<EImzaDbContext>(o => o.UseInMemoryDatabase(_dbName));
        });
    }

    /// <summary>Verilen rol için geçerli bir admin JWT üretir (test kolaylığı).</summary>
    public string TokenFor(string role, Guid? id = null, bool mustChangePassword = false)
    {
        using var scope = Services.CreateScope();
        var tokens = scope.ServiceProvider.GetRequiredService<TokenService>();
        return tokens.CreateAdminToken(new User
        {
            Id = id ?? Guid.NewGuid(),
            Username = "test-" + role,
            Role = role,
            MustChangePassword = mustChangePassword,
        });
    }

    /// <summary>Seed ile oluşan süper adminin kimliğini döndürür.</summary>
    public async Task<User> GetSeededSuperAdminAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<EImzaDbContext>();
        return await db.Users.FirstAsync(u => u.Role == "super_admin");
    }
}
