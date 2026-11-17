using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using EImza.Core.Crypto;
using EImza.Core.Pki;

namespace EImza.Core.Tests;

public class PkiTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.UtcNow;

    private static byte[] Serial()
    {
        var b = RandomNumberGenerator.GetBytes(16);
        b[0] &= 0x7F;            // en yüksek biti temizle (pozitif seri no)
        if (b[0] == 0) b[0] = 1;
        return b;
    }

    [Fact]
    public void CreateRootCa_IsSelfSignedWithPrivateKey()
    {
        using var root = CertificateAuthority.CreateRootCa("EImza Kok CA", Now.AddDays(-1), Now.AddYears(10));

        Assert.Equal(root.SubjectName.Name, root.IssuerName.Name);
        Assert.True(root.HasPrivateKey);
    }

    [Fact]
    public void IssueCertificate_IssuerIsRoot()
    {
        using var root = CertificateAuthority.CreateRootCa("EImza Kok CA", Now.AddDays(-1), Now.AddYears(10));
        using var userKey = KeyGenerator.Generate();

        using var userCert = CertificateAuthority.IssueCertificate(
            root, userKey, "Dr. Test", Now.AddDays(-1), Now.AddYears(2), Serial());

        Assert.Equal(root.SubjectName.Name, userCert.IssuerName.Name);
    }

    [Fact]
    public void IssuedCertificate_ValidatesAgainstItsRoot()
    {
        using var root = CertificateAuthority.CreateRootCa("EImza Kok CA", Now.AddDays(-1), Now.AddYears(10));
        using var userKey = KeyGenerator.Generate();
        using var userCert = CertificateAuthority.IssueCertificate(
            root, userKey, "Dr. Test", Now.AddDays(-1), Now.AddYears(2), Serial());

        var valid = CertificateValidator.ValidateChain(userCert, root, Now);

        Assert.True(valid);
    }

    [Fact]
    public void ValidateChain_CertificateFromDifferentRoot_ReturnsFalse()
    {
        using var root1 = CertificateAuthority.CreateRootCa("Kok CA 1", Now.AddDays(-1), Now.AddYears(10));
        using var root2 = CertificateAuthority.CreateRootCa("Kok CA 2", Now.AddDays(-1), Now.AddYears(10));
        using var userKey = KeyGenerator.Generate();
        using var userCert = CertificateAuthority.IssueCertificate(
            root1, userKey, "Dr. Test", Now.AddDays(-1), Now.AddYears(2), Serial());

        var valid = CertificateValidator.ValidateChain(userCert, root2, Now);

        Assert.False(valid);
    }

    [Fact]
    public void ValidateChain_ExpiredCertificate_ReturnsFalse()
    {
        using var root = CertificateAuthority.CreateRootCa("EImza Kok CA", Now.AddYears(-5), Now.AddYears(10));
        using var userKey = KeyGenerator.Generate();
        using var userCert = CertificateAuthority.IssueCertificate(
            root, userKey, "Dr. Test", Now.AddDays(-10), Now.AddDays(-1), Serial()); // süresi dolmuş

        var valid = CertificateValidator.ValidateChain(userCert, root, Now);

        Assert.False(valid);
    }
}
