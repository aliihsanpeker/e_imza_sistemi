using System.Security.Cryptography;
using System.Text.Json;
using EImza.Core.Crypto;
using EImza.Core.Flash;

namespace EImza.Desktop.Core;

public record SignResult(byte[] SignedPdf, string DocumentHash, Guid SignatureId, Guid CertificateId);

/// <summary>
/// İmzacı akışı: flash'ten oku → PIN ile anahtarı çöz → görsel imzayı PDF'e göm →
/// nihai PDF'i özetle ve imzala → imza kaydını sunucuya gönder.
/// Özel anahtar sadece bu bilgisayarda kullanılır, sunucuya gitmez.
/// </summary>
public class SigningService(ApiClient api)
{
    public async Task<SignResult> SignPdfAsync(
        string flashDirectory, string pin, byte[] inputPdf, SignaturePlacement placement, string documentName)
    {
        // Önce bağlantıyı doğrula: backend VEYA veritabanı erişilemiyorsa HİÇ imzalama.
        // Aksi halde belge yerelde imzalanıp kaydı sunucuya düşmeyebilir ve "imzalandı" sanılır.
        if (!await api.IsBackendReadyAsync())
            throw new BackendUnavailableException();

        var bundle = FlashStore.Read(flashDirectory);

        // PIN ile özel anahtarı çöz (yanlış PIN => CryptographicException)
        var pkcs8 = PinProtector.Unprotect(bundle.EncryptedPrivateKey, pin);
        using var key = ECDsa.Create();
        key.ImportPkcs8PrivateKey(pkcs8, out _);

        var certificateId = ExtractCertificateId(bundle.UserInfoJson);

        // Görsel imzayı göm → nihai PDF (görsel yoksa belge olduğu gibi imzalanır)
        var finalPdf = bundle.VisualSignature.Length > 0
            ? PdfStamper.Stamp(inputPdf, bundle.VisualSignature, placement)
            : inputPdf;

        // Nihai PDF'i özetle ve imzala
        var hash = Hasher.ComputeSha256(finalPdf);
        var hashHex = Convert.ToHexString(hash).ToLowerInvariant();
        var signature = Signer.SignHash(key, hash);

        var signatureId = await api.SubmitSignatureAsync(
            hashHex, Convert.ToBase64String(signature), certificateId, documentName, DateTimeOffset.UtcNow);

        return new SignResult(finalPdf, hashHex, signatureId, certificateId);
    }

    private static Guid ExtractCertificateId(string userInfoJson)
    {
        using var doc = JsonDocument.Parse(userInfoJson);
        return doc.RootElement.GetProperty("certificateId").GetGuid();
    }

    /// <summary>Flash'tan sertifika kimliğini okur (PIN gerektirmez; imza geçmişi için).</summary>
    public static Guid ReadCertificateId(string flashDirectory)
    {
        var bundle = FlashStore.Read(flashDirectory);
        return ExtractCertificateId(bundle.UserInfoJson);
    }
}
