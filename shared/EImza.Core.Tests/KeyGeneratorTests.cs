using System.Security.Cryptography;
using EImza.Core.Crypto;

namespace EImza.Core.Tests;

public class KeyGeneratorTests
{
    [Fact]
    public void Generate_ReturnsP256Key()
    {
        using var key = KeyGenerator.Generate();

        Assert.Equal(256, key.KeySize);
    }

    [Fact]
    public void Generate_ProducesDifferentKeyEachTime()
    {
        using var a = KeyGenerator.Generate();
        using var b = KeyGenerator.Generate();

        var pubA = a.ExportSubjectPublicKeyInfo();
        var pubB = b.ExportSubjectPublicKeyInfo();

        Assert.NotEqual(pubA, pubB);
    }
}
