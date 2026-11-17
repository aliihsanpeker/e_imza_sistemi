using EImza.Core.Crypto;

namespace EImza.Core.Tests;

public class PasswordHasherTests
{
    [Fact]
    public void Hash_ThenVerify_CorrectPassword_ReturnsTrue()
    {
        var encoded = PasswordHasher.Hash("Sifre.123");

        Assert.True(PasswordHasher.Verify("Sifre.123", encoded));
    }

    [Fact]
    public void Verify_WrongPassword_ReturnsFalse()
    {
        var encoded = PasswordHasher.Hash("Sifre.123");

        Assert.False(PasswordHasher.Verify("yanlis-sifre", encoded));
    }

    [Fact]
    public void Hash_SamePasswordTwice_ProducesDifferentHashes()
    {
        // Rastgele tuz => aynı parola bile farklı özet üretir.
        var a = PasswordHasher.Hash("Sifre.123");
        var b = PasswordHasher.Hash("Sifre.123");

        Assert.NotEqual(a, b);
    }

    [Fact]
    public void Verify_MalformedEncoded_ReturnsFalse()
    {
        Assert.False(PasswordHasher.Verify("Sifre.123", "bozuk-veri"));
    }
}
