using System.Security.Cryptography;

namespace EImza.Core.Crypto;

/// <summary>Belge özetleri (SHA-256).</summary>
public static class Hasher
{
    public static byte[] ComputeSha256(byte[] data) => SHA256.HashData(data);

    public static string ComputeSha256Hex(byte[] data) =>
        Convert.ToHexString(SHA256.HashData(data)).ToLowerInvariant();
}
