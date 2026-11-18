using System.Net;
using System.Net.Http.Json;

namespace EImza.Desktop.Core;

/// <summary>Masaüstünün backend API ile konuştuğu istemci. Admin oturumunu (JWT) tutar.</summary>
public class ApiClient(HttpClient http)
{
    public string? Token { get; private set; }
    public bool IsAuthenticated => Token is not null;

    public async Task<LoginResult> LoginAsync(string username, string password)
    {
        var resp = await http.PostAsJsonAsync("/api/auth/login", new { username, password });
        await EnsureOkAsync(resp);
        var body = (await resp.Content.ReadFromJsonAsync<LoginResult>())!;
        Token = body.Token;
        http.DefaultRequestHeaders.Authorization = new("Bearer", Token);
        return body;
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
