using System.Text;
using System.Security.Cryptography;
using EImza.Core.Crypto;

namespace EImza.Core.Tests;

public class SignerTests
{
    private static byte[] Hash(string s) => Hasher.ComputeSha256(Encoding.UTF8.GetBytes(s));

    [Fact]
    public void SignThenVerify_SameKeyAndHash_ReturnsTrue()
    {
        using var key = KeyGenerator.Generate();
        var hash = Hash("etik-kurul-basvuru.pdf");

        var signature = Signer.SignHash(key, hash);
        var valid = Signer.VerifyHash(key, hash, signature);

        Assert.True(valid);
    }

    [Fact]
    public void Verify_TamperedHash_ReturnsFalse()
    {
        using var key = KeyGenerator.Generate();
        var signature = Signer.SignHash(key, Hash("orijinal belge"));

        var valid = Signer.VerifyHash(key, Hash("degistirilmis belge"), signature);

        Assert.False(valid);
    }

    [Fact]
    public void Verify_WrongKey_ReturnsFalse()
    {
        using var signingKey = KeyGenerator.Generate();
        using var otherKey = KeyGenerator.Generate();
        var hash = Hash("belge");
        var signature = Signer.SignHash(signingKey, hash);

        var valid = Signer.VerifyHash(otherKey, hash, signature);

        Assert.False(valid);
    }

    [Fact]
    public void Verify_WithExportedPublicKeyOnly_ReturnsTrue()
    {
        // Backend yalnızca açık anahtarla doğrular; bu senaryoyu test eder.
        byte[] signature;
        byte[] publicKeyInfo;
        var hash = Hash("belge");

        using (var signingKey = KeyGenerator.Generate())
        {
            signature = Signer.SignHash(signingKey, hash);
            publicKeyInfo = signingKey.ExportSubjectPublicKeyInfo();
        }

        using var publicOnly = ECDsa.Create();
        publicOnly.ImportSubjectPublicKeyInfo(publicKeyInfo, out _);

        Assert.True(Signer.VerifyHash(publicOnly, hash, signature));
    }
}
