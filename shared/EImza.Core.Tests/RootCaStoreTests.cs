using System.Security.Cryptography;
using EImza.Core.Crypto;
using EImza.Core.Pki;

namespace EImza.Core.Tests;

public class RootCaStoreTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.UtcNow;
    private static string TempPfx() => Path.Combine(Path.GetTempPath(), "eimza-ca-" + Guid.NewGuid() + ".pfx");

    [Fact]
    public void SaveThenLoad_PreservesPrivateKey_CanIssueAndValidate()
    {
        var path = TempPfx();
        try
        {
            using var root = CertificateAuthority.CreateRootCa("EImza Kok CA", Now.AddDays(-1), Now.AddYears(10));
            RootCaStore.Save(root, path, "ca-parola");

            using var loaded = RootCaStore.Load(path, "ca-parola");

            // Yüklenen kök ile kullanıcı sertifikası imzalanabilmeli ve zincir doğrulanmalı
            using var userKey = KeyGenerator.Generate();
            var serial = RandomNumberGenerator.GetBytes(16); serial[0] &= 0x7F; if (serial[0] == 0) serial[0] = 1;
            using var userCert = CertificateAuthority.IssueCertificate(loaded, userKey, "Dr. Test", Now.AddDays(-1), Now.AddYears(2), serial);

            Assert.True(CertificateValidator.ValidateChain(userCert, loaded, Now));
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }

    [Fact]
    public void Load_WrongPassword_Throws()
    {
        var path = TempPfx();
        try
        {
            using var root = CertificateAuthority.CreateRootCa("EImza Kok CA", Now.AddDays(-1), Now.AddYears(10));
            RootCaStore.Save(root, path, "dogru-parola");

            Assert.ThrowsAny<CryptographicException>(() => RootCaStore.Load(path, "yanlis-parola"));
        }
        finally
        {
            if (File.Exists(path)) File.Delete(path);
        }
    }
}
