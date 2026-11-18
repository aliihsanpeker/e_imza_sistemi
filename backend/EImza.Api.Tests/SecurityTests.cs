using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace EImza.Api.Tests;

/// <summary>
/// Güvenlik sertleştirmeleri: ilk-giriş parola zorlaması, login kaba kuvvet kilidi,
/// imza listeleme yetkisi.
/// </summary>
public class SecurityTests : IClassFixture<CustomWebAppFactory>
{
    private readonly CustomWebAppFactory _factory;

    public SecurityTests(CustomWebAppFactory factory) => _factory = factory;

    private HttpClient Authed(string token)
    {
        var c = _factory.CreateClient();
        c.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return c;
    }

    [Fact]
    public async Task Parola_degismeden_diger_islemler_403()
    {
        var token = _factory.TokenFor("super_admin", mustChangePassword: true);
        var client = Authed(token);

        var resp = await client.GetAsync("/api/activity-logs");
        Assert.Equal(HttpStatusCode.Forbidden, resp.StatusCode);
        Assert.Contains("password_change_required", await resp.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Parola_degistirme_ucu_guard_tarafindan_bloklanmaz()
    {
        var token = _factory.TokenFor("super_admin", mustChangePassword: true);
        var client = Authed(token);

        // Guard geçişine izin verir; token'daki kullanıcı DB'de olmadığından 401 döner (403 değil).
        var resp = await client.PostAsJsonAsync("/api/auth/change-password",
            new { currentPassword = "x", newPassword = "yenisifre123" });

        Assert.NotEqual(HttpStatusCode.Forbidden, resp.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }

    [Fact]
    public async Task Cok_hatali_giristen_sonra_kilit_429()
    {
        var client = _factory.CreateClient();
        object body = new { username = "bruteforce-test", password = "yanlis" };

        for (var i = 0; i < 5; i++)
        {
            var r = await client.PostAsJsonAsync("/api/auth/login", body);
            Assert.Equal(HttpStatusCode.Unauthorized, r.StatusCode);
        }

        var locked = await client.PostAsJsonAsync("/api/auth/login", body);
        Assert.Equal(HttpStatusCode.TooManyRequests, locked.StatusCode);
    }

    [Fact]
    public async Task Imza_listeleme_yetkisiz_401()
    {
        var client = _factory.CreateClient();
        var resp = await client.GetAsync($"/api/signatures?userId={Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }

    [Fact]
    public async Task Imza_listeleme_admin_ile_200()
    {
        var client = Authed(_factory.TokenFor("admin"));
        var resp = await client.GetAsync($"/api/signatures?userId={Guid.NewGuid()}");
        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
    }
}
