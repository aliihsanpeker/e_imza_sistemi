using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace EImza.Api.Tests;

/// <summary>
/// Sağlık kontrolü (DB dahil) ve denetim kaydı (activity_log) uçları.
/// </summary>
public class HealthAndLogsTests : IClassFixture<CustomWebAppFactory>
{
    private readonly CustomWebAppFactory _factory;

    public HealthAndLogsTests(CustomWebAppFactory factory) => _factory = factory;

    [Fact]
    public async Task Health_DB_erisilebilirken_ok_doner()
    {
        var client = _factory.CreateClient();
        var resp = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var body = await resp.Content.ReadFromJsonAsync<HealthBody>();
        Assert.Equal("ok", body!.Status);
        Assert.Equal("ok", body.Db);
    }

    [Fact]
    public async Task ActivityLogs_yetkisiz_401()
    {
        var client = _factory.CreateClient();
        var resp = await client.GetAsync("/api/activity-logs");
        Assert.Equal(HttpStatusCode.Unauthorized, resp.StatusCode);
    }

    [Fact]
    public async Task Islem_makine_adi_ve_aktor_adi_ile_loglanir()
    {
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", _factory.TokenFor("super_admin"));
        client.DefaultRequestHeaders.Add("X-Machine-Name", "TEST-PC");

        // Loglanan bir işlem üret (imzacı oluşturma).
        var create = await client.PostAsJsonAsync("/api/users",
            new { fullName = "Log Testi", identifier = "LOG-1", email = "" });
        Assert.Equal(HttpStatusCode.Created, create.StatusCode);

        // Denetim kaydında makine adı + aktör adı görünmeli.
        var logs = await client.GetFromJsonAsync<List<LogBody>>("/api/activity-logs?action=create_user");
        Assert.NotNull(logs);
        var entry = logs!.FirstOrDefault(l => l.MachineName == "TEST-PC");
        Assert.NotNull(entry);
        Assert.Equal("create_user", entry!.Action);
        Assert.Equal("test-super_admin", entry.ActorName); // token'daki kullanıcı adı
    }

    private record HealthBody(string Status, string Db);
    private record LogBody(string Action, string? ActorName, string? MachineName, string? IpAddress);
}
