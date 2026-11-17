using System.Security.Cryptography;

namespace EImza.Core.Crypto;

/// <summary>Özet üzerinde ECDSA imzalama ve doğrulama.</summary>
public static class Signer
{
    public static byte[] SignHash(ECDsa privateKey, byte[] hash) => privateKey.SignHash(hash);

    public static bool VerifyHash(ECDsa publicKey, byte[] hash, byte[] signature) =>
        publicKey.VerifyHash(hash, signature);
}
