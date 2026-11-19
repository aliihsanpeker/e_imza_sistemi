using System.IO;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text.Json;
using EImza.Core.Crypto;
using EImza.Core.Flash;
using EImza.Core.Pki;

namespace EImza.Desktop.Core;

public record EnrollmentRequest(
    string FullName, string Identifier, string Email, string Pin,
    int ValidityYears, byte[] VisualSignature, string FlashDirectory);

public record EnrollmentResult(Guid UserId, Guid CertificateId, string SerialNumber);

/// <summary>
/// Masaüstü admin akışlarının orkestrasyonu: kök CA kurulumu ve kullanıcı kaydı
/// (sunucuya kayıt + anahtar üretimi + sertifika + flash). Özel anahtar sunucuya gitmez.
/// </summary>
public class EnrollmentService(ApiClient api)
{
    /// <summary>İlk kurulum: kök CA üret, PFX olarak sakla, açık sertifikasını sunucuya kaydet.</summary>
    public async Task<X509Certificate2> CreateAndRegisterRootCaAsync(string caName, string pfxPath, string pfxPassword)
    {
        var now = DateTimeOffset.UtcNow;
        var root = CertificateAuthority.CreateRootCa(caName, now.AddDays(-1), now.AddYears(10));
        RootCaStore.Save(root, pfxPath, pfxPassword);
        await api.RegisterCaAsync(caName, root.ExportCertificatePem());
        return root;
    }

    /// <summary>
    /// Yeni imzacı kaydı: sunucuda kullanıcı oluştur → anahtar üret → sertifika imzala →
    /// sunucuya kaydet → flash'e yaz (PIN ile şifreli anahtar + sertifika + görsel imza).
    /// </summary>
    public async Task<EnrollmentResult> EnrollUserAsync(X509Certificate2 rootCa, EnrollmentRequest req)
    {
        var now = DateTimeOffset.UtcNow;
        var userId = await api.CreateUserAsync(req.FullName, req.Identifier, req.Email);

        using var userKey = KeyGenerator.Generate();
        var serial = NewSerial();
        var validFrom = now.AddDays(-1);
        var validTo = now.AddYears(req.ValidityYears);
        using var userCert = CertificateAuthority.IssueCertificate(rootCa, userKey, req.FullName, validFrom, validTo, serial);

        var certPem = userCert.ExportCertificatePem();
        var publicKeyPem = new string(PemEncoding.Write("PUBLIC KEY", userKey.ExportSubjectPublicKeyInfo()));
        var serialHex = Convert.ToHexString(serial);
        var certId = await api.RegisterCertificateAsync(userId, publicKeyPem, certPem, serialHex, validFrom, validTo);

        var encryptedKey = PinProtector.Protect(userKey.ExportPkcs8PrivateKey(), req.Pin);
        var userJson = JsonSerializer.Serialize(new
        {
            userId,
            certificateId = certId,
            fullName = req.FullName,
            identifier = req.Identifier,
        });
        // Dosyalar seçilen klasörün köküne değil, standart 'eimza' alt klasörüne yazılır.
        var flashDir = Path.Combine(req.FlashDirectory, FlashStore.FolderName);
        FlashStore.Write(flashDir, new FlashBundle(encryptedKey, certPem, req.VisualSignature, userJson));

        return new EnrollmentResult(userId, certId, serialHex);
    }

    private static byte[] NewSerial()
    {
        var b = RandomNumberGenerator.GetBytes(16);
        b[0] &= 0x7F;
        if (b[0] == 0) b[0] = 1;
        return b;
    }
}
