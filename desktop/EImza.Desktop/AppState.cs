using System.IO;
using System.Net.Http;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using EImza.Desktop.Core;

namespace EImza.Desktop;

/// <summary>Uygulama genelinde paylaşılan oturum durumu (API istemcisi, yüklü kök CA).</summary>
public class AppState
{
    public static AppState Current { get; } = new();

    /// <summary>Sunucu adresi kullanıcıya sorulmaz; config'ten (eimza.config.json) ya da varsayılandan gelir.</summary>
    public const string DefaultBaseUrl = "http://localhost:5080";
    public static string ApiBaseUrl { get; } = ResolveBaseUrl();

    public ApiClient? Api { get; private set; }
    public EnrollmentService? Enroll { get; private set; }
    public X509Certificate2? RootCa { get; set; }

    public bool IsConnected => Api?.IsAuthenticated == true;
    public bool IsSuperAdmin => Api?.IsSuperAdmin == true;

    /// <summary>Yönetim oturumu için API istemcisini hazırlar (base URL sabit).</summary>
    public void Connect()
    {
        var http = new HttpClient { BaseAddress = new Uri(ApiBaseUrl) };
        Api = new ApiClient(http);
        Enroll = new EnrollmentService(Api);
    }

    /// <summary>Yönetim oturumunu kapatır.</summary>
    public void Disconnect()
    {
        Api = null;
        Enroll = null;
        RootCa = null;
    }

    /// <summary>Oturum gerektirmeyen akışlar (imzalama, geçmiş) için taze istemci.</summary>
    public static ApiClient NewAnonymousClient() =>
        new(new HttpClient { BaseAddress = new Uri(ApiBaseUrl) });

    private static string ResolveBaseUrl()
    {
        try
        {
            var path = Path.Combine(AppContext.BaseDirectory, "eimza.config.json");
            if (File.Exists(path))
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(path));
                if (doc.RootElement.TryGetProperty("apiBaseUrl", out var v) &&
                    v.GetString() is { Length: > 0 } s)
                    return s.TrimEnd('/');
            }
        }
        catch { /* bozuk config → varsayılan */ }
        return DefaultBaseUrl;
    }
}
