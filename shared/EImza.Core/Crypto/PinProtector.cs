using System.Security.Cryptography;
using System.Text;
using Konscious.Security.Cryptography;

namespace EImza.Core.Crypto;

/// <summary>
/// Özel anahtarı PIN ile korur: PIN'den Argon2id ile anahtar türetir,
/// AES-256-GCM ile şifreler. Yanlış PIN veya bozulmuş veri çözmede hata verir.
///
/// Blob düzeni: [salt(16)][nonce(12)][tag(16)][ciphertext(...)]
/// </summary>
public static class PinProtector
{
    private const int SaltSize = 16;
    private const int NonceSize = 12; // AES-GCM standart nonce
    private const int TagSize = 16;   // AES-GCM standart tag
    private const int KeySize = 32;   // AES-256

    // Argon2id parametreleri (makul güvenlik / hız dengesi)
    private const int Argon2MemoryKb = 32 * 1024; // 32 MB
    private const int Argon2Iterations = 3;
    private const int Argon2Parallelism = 2;

    public static byte[] Protect(byte[] plaintext, string pin)
    {
        ArgumentNullException.ThrowIfNull(plaintext);
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var nonce = RandomNumberGenerator.GetBytes(NonceSize);
        var key = DeriveKey(pin, salt);

        var ciphertext = new byte[plaintext.Length];
        var tag = new byte[TagSize];
        using (var aes = new AesGcm(key, TagSize))
        {
            aes.Encrypt(nonce, plaintext, ciphertext, tag);
        }
        CryptographicOperations.ZeroMemory(key);

        var blob = new byte[SaltSize + NonceSize + TagSize + ciphertext.Length];
        var offset = 0;
        Buffer.BlockCopy(salt, 0, blob, offset, SaltSize); offset += SaltSize;
        Buffer.BlockCopy(nonce, 0, blob, offset, NonceSize); offset += NonceSize;
        Buffer.BlockCopy(tag, 0, blob, offset, TagSize); offset += TagSize;
        Buffer.BlockCopy(ciphertext, 0, blob, offset, ciphertext.Length);
        return blob;
    }

    public static byte[] Unprotect(byte[] blob, string pin)
    {
        ArgumentNullException.ThrowIfNull(blob);
        if (blob.Length < SaltSize + NonceSize + TagSize)
            throw new CryptographicException("Geçersiz veri (çok kısa).");

        var offset = 0;
        var salt = blob.AsSpan(offset, SaltSize).ToArray(); offset += SaltSize;
        var nonce = blob.AsSpan(offset, NonceSize).ToArray(); offset += NonceSize;
        var tag = blob.AsSpan(offset, TagSize).ToArray(); offset += TagSize;
        var ciphertext = blob.AsSpan(offset).ToArray();

        var key = DeriveKey(pin, salt);
        var plaintext = new byte[ciphertext.Length];
        try
        {
            using var aes = new AesGcm(key, TagSize);
            aes.Decrypt(nonce, ciphertext, tag, plaintext); // yanlış PIN/bozuk veri => CryptographicException
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }
        return plaintext;
    }

    private static byte[] DeriveKey(string pin, byte[] salt)
    {
        using var argon2 = new Argon2id(Encoding.UTF8.GetBytes(pin))
        {
            Salt = salt,
            MemorySize = Argon2MemoryKb,
            Iterations = Argon2Iterations,
            DegreeOfParallelism = Argon2Parallelism,
        };
        return argon2.GetBytes(KeySize);
    }
}
