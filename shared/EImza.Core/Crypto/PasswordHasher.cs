using System.Security.Cryptography;
using System.Text;
using Konscious.Security.Cryptography;

namespace EImza.Core.Crypto;

/// <summary>
/// Admin parolalarını Argon2id ile özetler ve doğrular.
/// Kodlanmış biçim: "argon2id$&lt;saltB64&gt;$&lt;hashB64&gt;".
/// </summary>
public static class PasswordHasher
{
    private const string Scheme = "argon2id";
    private const int SaltSize = 16;
    private const int HashSize = 32;
    private const int MemoryKb = 32 * 1024;
    private const int Iterations = 3;
    private const int Parallelism = 2;

    public static string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var hash = Derive(password, salt);
        return $"{Scheme}${Convert.ToBase64String(salt)}${Convert.ToBase64String(hash)}";
    }

    public static bool Verify(string password, string encoded)
    {
        if (string.IsNullOrEmpty(encoded)) return false;

        var parts = encoded.Split('$');
        if (parts.Length != 3 || parts[0] != Scheme) return false;

        byte[] salt, expected;
        try
        {
            salt = Convert.FromBase64String(parts[1]);
            expected = Convert.FromBase64String(parts[2]);
        }
        catch (FormatException)
        {
            return false;
        }

        var actual = Derive(password, salt);
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }

    private static byte[] Derive(string password, byte[] salt)
    {
        using var argon2 = new Argon2id(Encoding.UTF8.GetBytes(password))
        {
            Salt = salt,
            MemorySize = MemoryKb,
            Iterations = Iterations,
            DegreeOfParallelism = Parallelism,
        };
        return argon2.GetBytes(HashSize);
    }
}
