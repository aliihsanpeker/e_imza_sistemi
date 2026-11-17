using System.Net.Http;
using System.Security.Cryptography.X509Certificates;
using EImza.Desktop.Core;

namespace EImza.Desktop;

/// <summary>Uygulama genelinde paylaşılan oturum durumu (API istemcisi, yüklü kök CA).</summary>
public class AppState
{
    public static AppState Current { get; } = new();

    public ApiClient? Api { get; private set; }
    public EnrollmentService? Enroll { get; private set; }
    public X509Certificate2? RootCa { get; set; }

    public bool IsConnected => Api?.IsAuthenticated == true;

    public void Connect(string baseUrl)
    {
        var http = new HttpClient { BaseAddress = new Uri(baseUrl) };
        Api = new ApiClient(http);
        Enroll = new EnrollmentService(Api);
    }
}
