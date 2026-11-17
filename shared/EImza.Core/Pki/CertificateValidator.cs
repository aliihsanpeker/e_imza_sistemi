using System.Security.Cryptography.X509Certificates;

namespace EImza.Core.Pki;

/// <summary>
/// Bir kullanıcı sertifikasının belirtilen kök CA'ya ait olup olmadığını ve
/// verilen anda geçerli olup olmadığını denetler. (İptal durumu DB katmanında.)
/// </summary>
public static class CertificateValidator
{
    public static bool ValidateChain(X509Certificate2 userCert, X509Certificate2 rootCa, DateTimeOffset at)
    {
        using var chain = new X509Chain();
        chain.ChainPolicy.RevocationMode = X509RevocationMode.NoCheck; // iptal DB'de kontrol edilir
        chain.ChainPolicy.TrustMode = X509ChainTrustMode.CustomRootTrust;
        chain.ChainPolicy.CustomTrustStore.Add(rootCa);
        chain.ChainPolicy.VerificationTime = at.UtcDateTime;

        return chain.Build(userCert);
    }
}
