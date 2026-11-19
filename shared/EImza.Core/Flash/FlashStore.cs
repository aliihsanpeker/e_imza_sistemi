namespace EImza.Core.Flash;

/// <summary>Flash'e yazılan paket: şifreli özel anahtar, sertifika, görsel imza, kullanıcı bilgisi.</summary>
public sealed record FlashBundle(
    byte[] EncryptedPrivateKey,
    string CertificatePem,
    byte[] VisualSignature,
    string UserInfoJson);

/// <summary>Flash (USB klasörü) üzerine imza paketini yazar ve okur.</summary>
public static class FlashStore
{
    /// <summary>Flash üzerinde paketin yazıldığı standart alt klasör adı.</summary>
    public const string FolderName = "eimza";

    private const string KeyFile = "key.bin";          // PIN ile şifreli özel anahtar
    private const string CertFile = "certificate.pem"; // kullanıcı sertifikası
    private const string SignatureFile = "signature.img"; // görsel imza
    private const string UserInfoFile = "user.json";   // kullanıcı meta

    public static void Write(string directory, FlashBundle bundle)
    {
        Directory.CreateDirectory(directory);
        File.WriteAllBytes(Path.Combine(directory, KeyFile), bundle.EncryptedPrivateKey);
        File.WriteAllText(Path.Combine(directory, CertFile), bundle.CertificatePem);
        File.WriteAllBytes(Path.Combine(directory, SignatureFile), bundle.VisualSignature);
        File.WriteAllText(Path.Combine(directory, UserInfoFile), bundle.UserInfoJson);
    }

    public static FlashBundle Read(string directory) => new(
        EncryptedPrivateKey: File.ReadAllBytes(Path.Combine(directory, KeyFile)),
        CertificatePem: File.ReadAllText(Path.Combine(directory, CertFile)),
        VisualSignature: File.ReadAllBytes(Path.Combine(directory, SignatureFile)),
        UserInfoJson: File.ReadAllText(Path.Combine(directory, UserInfoFile)));
}
