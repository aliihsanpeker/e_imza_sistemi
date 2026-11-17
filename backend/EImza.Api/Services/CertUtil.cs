using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace EImza.Api.Services;

/// <summary>Sertifika PEM'inden açık anahtar çıkarma yardımcıları.</summary>
public static class CertUtil
{
    /// <summary>Sertifika PEM'inden ECDSA açık anahtarını döndürür (çağıran dispose eder). Geçersizse null.</summary>
    public static ECDsa? PublicKeyFromPem(string certificatePem)
    {
        try
        {
            using var cert = X509Certificate2.CreateFromPem(certificatePem);
            return cert.GetECDsaPublicKey();
        }
        catch (CryptographicException)
        {
            return null;
        }
    }
}
