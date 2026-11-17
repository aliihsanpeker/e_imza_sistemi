using System.Text;
using EImza.Core.Crypto;

namespace EImza.Core.Tests;

public class HasherTests
{
    [Fact]
    public void ComputeSha256Hex_KnownVectorAbc_ReturnsExpectedHash()
    {
        // SHA-256("abc") bilinen test vektörü
        var data = Encoding.ASCII.GetBytes("abc");

        var hex = Hasher.ComputeSha256Hex(data);

        Assert.Equal("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", hex);
    }

    [Fact]
    public void ComputeSha256_DifferentInput_ProducesDifferentHash()
    {
        var a = Hasher.ComputeSha256(Encoding.UTF8.GetBytes("belge-1"));
        var b = Hasher.ComputeSha256(Encoding.UTF8.GetBytes("belge-2"));

        Assert.NotEqual(a, b);
    }

    [Fact]
    public void ComputeSha256_ReturnsThirtyTwoBytes()
    {
        var hash = Hasher.ComputeSha256(Encoding.UTF8.GetBytes("herhangi"));

        Assert.Equal(32, hash.Length);
    }
}
