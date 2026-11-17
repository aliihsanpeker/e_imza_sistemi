using System.Security.Cryptography.X509Certificates;

namespace EImza.Core.Pki;

/// <summary>
/// Kök CA'yı (özel anahtarıyla) parola korumalı PFX dosyası olarak saklar/okur.
/// Masaüstünde admin bu dosyayı güvende tutar; sunucuya ASLA gitmez.
/// </summary>
public static class RootCaStore
{
    public static void Save(X509Certificate2 rootCaWithPrivateKey, string path, string password)
    {
        var pfx = rootCaWithPrivateKey.Export(X509ContentType.Pfx, password);
        File.WriteAllBytes(path, pfx);
    }

    public static X509Certificate2 Load(string path, string password)
    {
        // Exportable + EphemeralKeySet: anahtar bellekte tutulur, kalıcı anahtar deposuna yazılmaz.
        return new X509Certificate2(
            File.ReadAllBytes(path),
            password,
            X509KeyStorageFlags.Exportable | X509KeyStorageFlags.EphemeralKeySet);
    }
}
