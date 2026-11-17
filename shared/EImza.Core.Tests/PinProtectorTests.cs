using System.Security.Cryptography;
using System.Text;
using EImza.Core.Crypto;

namespace EImza.Core.Tests;

public class PinProtectorTests
{
    private static readonly byte[] SecretKey = Encoding.UTF8.GetBytes("gizli-ozel-anahtar-verisi");
    private const string Pin = "12345678";

    [Fact]
    public void ProtectThenUnprotect_CorrectPin_ReturnsOriginal()
    {
        var blob = PinProtector.Protect(SecretKey, Pin);

        var recovered = PinProtector.Unprotect(blob, Pin);

        Assert.Equal(SecretKey, recovered);
    }

    [Fact]
    public void Unprotect_WrongPin_Throws()
    {
        var blob = PinProtector.Protect(SecretKey, Pin);

        Assert.ThrowsAny<CryptographicException>(() => PinProtector.Unprotect(blob, "87654321"));
    }

    [Fact]
    public void Protect_SameInputTwice_ProducesDifferentBlobs()
    {
        // Rastgele tuz/nonce sayesinde aynı girdi bile farklı şifreli çıktı verir.
        var a = PinProtector.Protect(SecretKey, Pin);
        var b = PinProtector.Protect(SecretKey, Pin);

        Assert.NotEqual(a, b);
    }

    [Fact]
    public void Unprotect_TamperedBlob_Throws()
    {
        var blob = PinProtector.Protect(SecretKey, Pin);
        blob[^1] ^= 0xFF; // son baytı boz

        Assert.ThrowsAny<CryptographicException>(() => PinProtector.Unprotect(blob, Pin));
    }
}
