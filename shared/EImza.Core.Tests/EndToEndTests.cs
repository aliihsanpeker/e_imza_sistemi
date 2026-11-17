using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using EImza.Core.Crypto;
using EImza.Core.Flash;
using EImza.Core.Pki;

namespace EImza.Core.Tests;

/// <summary>
/// Tüm akışı uçtan uca doğrular: admin anahtar üretir ve flash kurar →
/// imzacı flash'ten okuyup PIN ile imzalar → doğrulayıcı sertifika + imza ile doğrular.
/// </summary>
public class EndToEndTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.UtcNow;
    private const string Pin = "12345678";

    private static string TempDir() => Path.Combine(Path.GetTempPath(), "eimza-e2e-" + Guid.NewGuid());

    [Fact]
    public void FullFlow_SignedDocument_VerifiesAndChainValidates()
    {
        var flash = TempDir();
        try
        {
            // 1) ADMIN: kök CA, kullanıcı anahtarı, sertifika, PIN ile koru, flash'e yaz
            using var root = CertificateAuthority.CreateRootCa("EImza Kok CA", Now.AddDays(-1), Now.AddYears(10));
            using var userKey = KeyGenerator.Generate();
            var serial = RandomNumberGenerator.GetBytes(16);
            serial[0] &= 0x7F; if (serial[0] == 0) serial[0] = 1;
            using var userCert = CertificateAuthority.IssueCertificate(
                root, userKey, "Dr. Test", Now.AddDays(-1), Now.AddYears(2), serial);

            var encryptedKey = PinProtector.Protect(userKey.ExportPkcs8PrivateKey(), Pin);
            FlashStore.Write(flash, new FlashBundle(
                encryptedKey, userCert.ExportCertificatePem(), new byte[] { 0x10, 0x20 }, "{\"name\":\"Dr. Test\"}"));

            // 2) İMZACI: flash'ten oku, PIN ile çöz, nihai PDF'i imzala
            var bundle = FlashStore.Read(flash);
            var recoveredPkcs8 = PinProtector.Unprotect(bundle.EncryptedPrivateKey, Pin);
            using var signingKey = ECDsa.Create();
            signingKey.ImportPkcs8PrivateKey(recoveredPkcs8, out _);

            var pdfBytes = Encoding.UTF8.GetBytes("nihai pdf icerigi (gorsel imza gomulu)");
            var hash = Hasher.ComputeSha256(pdfBytes);
            var signature = Signer.SignHash(signingKey, hash);

            // 3) DOĞRULAYICI (backend): sertifikadan açık anahtar, imza + zincir doğrula
            using var certFromFlash = X509Certificate2.CreateFromPem(bundle.CertificatePem);
            using var publicKey = certFromFlash.GetECDsaPublicKey()!;

            Assert.True(Signer.VerifyHash(publicKey, hash, signature), "İmza doğrulanmalı");
            Assert.True(CertificateValidator.ValidateChain(certFromFlash, root, Now), "Zincir geçerli olmalı");

            // 4) Belge değiştirilirse imza tutmamalı
            var tamperedHash = Hasher.ComputeSha256(Encoding.UTF8.GetBytes("degistirilmis icerik"));
            Assert.False(Signer.VerifyHash(publicKey, tamperedHash, signature), "Değiştirilen belge geçersiz olmalı");
        }
        finally
        {
            if (Directory.Exists(flash)) Directory.Delete(flash, true);
        }
    }
}
