using System.Net;
using System.Net.Http.Json;

namespace EImza.Desktop.Core;

/// <summary>Masaüstünün backend API ile konuştuğu istemci. Admin oturumunu (JWT) tutar.</summary>
public class ApiClient
{
    private readonly HttpClient http;

    public ApiClient(HttpClient http)
    {
        this.http = http;
        // Denetim kaydı için: hangi PC (makine adı) + hangi uygulama/sürüm.
        if (!http.DefaultRequestHeaders.Contains("X-Machine-Name"))
            http.DefaultRequestHeaders.Add("X-Machine-Name", Environment.MachineName);
        if (http.DefaultRequestHeaders.UserAgent.Count == 0)
            http.DefaultRequestHeaders.UserAgent.ParseAdd("EImza-Desktop/1.0");
    }

    public string? Token { get; private set; }
    public bool IsAuthenticated => Token is not null;

    /// <summary>Giriş yapan yöneticinin rolü: "super_admin" veya "admin".</summary>
    public string? Role { get; private set; }
    public bool IsSuperAdmin => Role == "super_admin";

    public async Task<LoginResult> LoginAsync(string username, string password)
    {
        var resp = await http.PostAsJsonAsync("/api/auth/login", new { username, password });
        await EnsureOkAsync(resp);
        var body = (await resp.Content.ReadFromJsonAsync<LoginResult>())!;
        Token = body.Token;
        Role = body.Role;
        http.DefaultRequestHeaders.Authorization = new("Bearer", Token);
        return body;
    }

    // ---- Yönetici yönetimi (yalnızca süper admin) ----
    public async Task<CreateAdminResult> CreateAdminAsync(string fullName, string username, string identifier, string email, string role, string? tempPassword)
    {
        var resp = await http.PostAsJsonAsync("/api/admins", new { fullName, username, identifier, email, role, tempPassword });
        await EnsureOkAsync(resp);
        return (await resp.Content.ReadFromJsonAsync<CreateAdminResult>())!;
    }

    public async Task<IReadOnlyList<AdminResult>> ListAdminsAsync()
    {
        var resp = await http.GetAsync("/api/admins");
        await EnsureOkAsync(resp);
        return await resp.Content.ReadFromJsonAsync<List<AdminResult>>() ?? [];
    }

    public async Task SetAdminRoleAsync(Guid id, string role)
    {
        var resp = await http.PatchAsJsonAsync($"/api/admins/{id}/role", new { role });
        await EnsureOkAsync(resp);
    }

    public async Task<ResetPasswordResult> ResetAdminPasswordAsync(Guid id, string? tempPassword)
    {
        var resp = await http.PostAsJsonAsync($"/api/admins/{id}/reset-password", new { tempPassword });
        await EnsureOkAsync(resp);
        return (await resp.Content.ReadFromJsonAsync<ResetPasswordResult>())!;
    }

    // ---- Denetim kayıtları (admin + süper admin) ----
    public async Task<IReadOnlyList<ActivityLogResult>> ListActivityLogsAsync(string? action = null, int limit = 200)
    {
        var url = $"/api/activity-logs?limit={limit}";
        if (!string.IsNullOrWhiteSpace(action)) url += $"&action={Uri.EscapeDataString(action)}";
        var resp = await http.GetAsync(url);
        await EnsureOkAsync(resp);
        return await resp.Content.ReadFromJsonAsync<List<ActivityLogResult>>() ?? [];
    }

    /// <summary>
    /// İmza öncesi: backend VE veritabanı erişilebilir mi? /health DB'yi de pingler.
    /// Erişilemiyorsa false (imza atılmamalı).
    /// </summary>
    public async Task<bool> IsBackendReadyAsync()
    {
        try
        {
            var resp = await http.GetAsync("/health");
            if (!resp.IsSuccessStatusCode) return false;
            var body = await resp.Content.ReadFromJsonAsync<HealthResult>();
            return body is { Status: "ok", Db: "ok" };
        }
        catch
        {
            return false;
        }
    }

    /// <summary>Parolayı değiştirir (ilk girişte zorunlu). Başarılıysa must_change kalkar.</summary>
    public async Task ChangePasswordAsync(string currentPassword, string newPassword)
    {
        var resp = await http.PostAsJsonAsync("/api/auth/change-password", new { currentPassword, newPassword });
        await EnsureOkAsync(resp);
    }

    public async Task RegisterCaAsync(string name, string certificatePem)
    {
        var resp = await http.PostAsJsonAsync("/api/ca-certificates", new { name, certificatePem });
        await EnsureOkAsync(resp);
    }

    public async Task<CaResult?> GetActiveCaAsync()
    {
        var resp = await http.GetAsync("/api/ca-certificates/active");
        if (resp.StatusCode == HttpStatusCode.NotFound) return null;
        await EnsureOkAsync(resp);
        return await resp.Content.ReadFromJsonAsync<CaResult>();
    }

    public async Task<Guid> CreateUserAsync(string fullName, string identifier, string email)
    {
        var resp = await http.PostAsJsonAsync("/api/users", new { fullName, identifier, email });
        await EnsureOkAsync(resp);
        return (await resp.Content.ReadFromJsonAsync<IdResult>())!.Id;
    }

    public async Task<IReadOnlyList<UserResult>> ListUsersAsync()
    {
        var resp = await http.GetAsync("/api/users");
        await EnsureOkAsync(resp);
        return await resp.Content.ReadFromJsonAsync<List<UserResult>>() ?? [];
    }

    /// <summary>Kullanıcıyı aktif/pasif yapar.</summary>
    public async Task SetUserStatusAsync(Guid userId, string status)
    {
        var resp = await http.PatchAsJsonAsync($"/api/users/{userId}", new { status });
        await EnsureOkAsync(resp);
    }

    /// <summary>Bir kullanıcının sertifikalarını getirir (iptal için kimlik/durum).</summary>
    public async Task<IReadOnlyList<UserCertificateResult>> ListUserCertificatesAsync(Guid userId)
    {
        var resp = await http.GetAsync($"/api/users/{userId}/certificates");
        await EnsureOkAsync(resp);
        return await resp.Content.ReadFromJsonAsync<List<UserCertificateResult>>() ?? [];
    }

    /// <summary>Kullanıcıyı kalıcı siler (sertifikaları + imzaları ile). Denetim kaydı korunur.</summary>
    public async Task DeleteUserAsync(Guid userId, string? reason)
    {
        var req = new HttpRequestMessage(HttpMethod.Delete, $"/api/users/{userId}")
        {
            Content = JsonContent.Create(new { reason })
        };
        var resp = await http.SendAsync(req);
        await EnsureOkAsync(resp);
    }

    public async Task<Guid> RegisterCertificateAsync(Guid userId, string publicKeyPem, string certificatePem,
        string serialNumber, DateTimeOffset validFrom, DateTimeOffset validTo)
    {
        var resp = await http.PostAsJsonAsync("/api/certificates",
            new { userId, publicKeyPem, certificatePem, serialNumber, validFrom, validTo });
        await EnsureOkAsync(resp);
        return (await resp.Content.ReadFromJsonAsync<IdResult>())!.Id;
    }

    /// <summary>İmza kaydı gönderir (oturum gerektirmez; backend imzayı doğrulayıp saklar).</summary>
    public async Task<Guid> SubmitSignatureAsync(string documentHash, string signatureValue,
        Guid certificateId, string documentName, DateTimeOffset signedAtClient)
    {
        var resp = await http.PostAsJsonAsync("/api/signatures",
            new { documentHash, signatureValue, certificateId, documentName, signedAtClient });
        await EnsureOkAsync(resp);
        return (await resp.Content.ReadFromJsonAsync<IdResult>())!.Id;
    }

    /// <summary>İmzacının kendi imza geçmişi (flash'teki sertifika kimliğiyle; giriş gerektirmez).</summary>
    public async Task<IReadOnlyList<SignatureResult>> ListMySignaturesAsync(Guid certificateId)
    {
        var resp = await http.GetAsync($"/api/signatures/mine?certificateId={certificateId}");
        await EnsureOkAsync(resp);
        return await resp.Content.ReadFromJsonAsync<List<SignatureResult>>() ?? [];
    }

    public async Task RevokeCertificateAsync(Guid certificateId, string reason)
    {
        var resp = await http.PostAsJsonAsync($"/api/certificates/{certificateId}/revoke", new { reason });
        await EnsureOkAsync(resp);
    }

    private static async Task EnsureOkAsync(HttpResponseMessage resp)
    {
        if (resp.IsSuccessStatusCode) return;
        var body = await resp.Content.ReadAsStringAsync();
        throw new ApiException((int)resp.StatusCode, body);
    }
}
