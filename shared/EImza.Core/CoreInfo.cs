namespace EImza.Core;

/// <summary>
/// EImza.Core — backend ve masaüstünün paylaştığı kriptografi kütüphanesi.
/// Gerçek bileşenler Faz 1'de eklenecek:
///   Crypto/   -> KeyGenerator, Signer, Hasher, PinProtector
///   Pki/      -> CertificateAuthority, CertificateValidator
///   Flash/    -> FlashStore
/// Ayrıntı: docs/5-tasks.md (Faz 1)
/// </summary>
public static class CoreInfo
{
    public const string Name = "EImza.Core";
    public const string SignatureAlgorithm = "ECDSA-P256-SHA256";
}
