using EImza.Core.Flash;

namespace EImza.Core.Tests;

public class FlashStoreTests
{
    private static string TempDir() => Path.Combine(Path.GetTempPath(), "eimza-test-" + Guid.NewGuid());

    [Fact]
    public void WriteThenRead_RoundTripsAllFields()
    {
        var dir = TempDir();
        try
        {
            var bundle = new FlashBundle(
                EncryptedPrivateKey: new byte[] { 1, 2, 3, 4 },
                CertificatePem: "-----BEGIN CERTIFICATE-----\nABC\n-----END CERTIFICATE-----",
                VisualSignature: new byte[] { 9, 8, 7 },
                UserInfoJson: "{\"name\":\"Dr. Test\"}");

            FlashStore.Write(dir, bundle);
            var read = FlashStore.Read(dir);

            Assert.Equal(bundle.EncryptedPrivateKey, read.EncryptedPrivateKey);
            Assert.Equal(bundle.CertificatePem, read.CertificatePem);
            Assert.Equal(bundle.VisualSignature, read.VisualSignature);
            Assert.Equal(bundle.UserInfoJson, read.UserInfoJson);
        }
        finally
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }
    }

    [Fact]
    public void Read_NonExistentFlash_Throws()
    {
        Assert.ThrowsAny<IOException>(() => FlashStore.Read(TempDir()));
    }
}
