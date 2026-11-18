using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using EImza.Api.Data;
using Microsoft.Extensions.DependencyInjection;

namespace EImza.Api.Tests;

/// <summary>
/// Yönetici yönetimi uçlarının rol/yetki kuralları. Giriş kullanıcı adı + parola,
/// e-posta doğrulama yok (tasarım kararı).
/// </summary>
public class AdminsEndpointsTests : IClassFixture<CustomWebAppFactory>
{
    private readonly CustomWebAppFactory _factory;

    public AdminsEndpointsTests(CustomWebAppFactory factory) => _factory = factory;

    private HttpClient Client(string? role = null, Guid? id = null)
    {
        var client = _factory.CreateClient();
        if (role is not null)
            client.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", _factory.TokenFor(role, id));
        return client;
    }

    [Fact]
    public void Seed_bir_super_admin_olusturur()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<EImzaDbContext>();
        var count = db.Users.Count(u => u.Role == "super_admin");
        Assert.True(count >= 1);
    }

    [Fact]
    public async Task SuperAdmin_yeni_admin_olusturabilir()
    {
        var client = Client("super_admin");
        var resp = await client.PostAsJsonAsync("/api/admins",
            new { fullName = "Yeni Yonetici", username = "yonetici1", email = "", role = "admin", tempPassword = (string?)null });

        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
        var body = await resp.Content.ReadFromJsonAsync<CreateAdminBody>();
        Assert.NotNull(body);
        Assert.Equal("yonetici1", body!.Username);
        Assert.Equal("admin", body.Role);
        Assert.False(string.IsNullOrWhiteSpace(body.TempPassword)); // elden verilecek geçici parola
    }

    [Fact]
    public async Task Admin_yeni_admin_olusturamaz()
    {
        var client = Client("admin"); // normal admin
        var resp = await client.PostAsJsonAsync("/api/admins",
            new { fullName = "X", username = "xadmin", email = "", role = "admin", tempPassword = (string?)null });

        Assert.Equal(HttpStatusCode.Forbidden, resp.StatusCode);
    }

    [Fact]
    public async Task Yetkisiz_istek_401_doner()
    {
        var client = Client(); // token yok
        var resp = await client.PostAsJsonAsync("/api/admins",
            new { fullName = "X", username = "yadmin", email = "", role = "admin", tempPassword = (string?)null });

        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }

    [Fact]
    public async Task Son_super_admin_dusurulemez()
    {
        var superAdmin = await _factory.GetSeededSuperAdminAsync();
        var client = Client("super_admin", superAdmin.Id);

        var resp = await client.PatchAsJsonAsync($"/api/admins/{superAdmin.Id}/role",
            new { role = "admin" });

        Assert.Equal(HttpStatusCode.BadRequest, resp.StatusCode);
        var text = await resp.Content.ReadAsStringAsync();
        Assert.Contains("last_super_admin", text);
    }

    [Fact]
    public async Task Admin_imzaci_olusturabilir_regresyon()
    {
        var client = Client("admin");
        var resp = await client.PostAsJsonAsync("/api/users",
            new { fullName = "Imzaci", identifier = "IMZ-1", email = "imz@x" });

        Assert.Equal(HttpStatusCode.Created, resp.StatusCode);
    }

    private record CreateAdminBody(Guid Id, string Username, string Role, string TempPassword);
}
