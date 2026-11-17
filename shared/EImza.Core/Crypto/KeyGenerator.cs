using System.Security.Cryptography;

namespace EImza.Core.Crypto;

/// <summary>ECDSA P-256 anahtar çifti üretimi.</summary>
public static class KeyGenerator
{
    public static ECDsa Generate() => ECDsa.Create(ECCurve.NamedCurves.nistP256);
}
