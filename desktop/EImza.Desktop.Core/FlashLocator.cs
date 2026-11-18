using System.IO;
using System.Text.Json;

namespace EImza.Desktop.Core;

/// <summary>Takılı sürücülerde geçerli bir e-imza flash'ı (user.json) arar.</summary>
public static class FlashLocator
{
    public record FlashInfo(string Directory, string OwnerName);

    /// <summary>Tüm hazır sürücülerin kökünde bir flash paketi arar; ilk bulduğunu döndürür.</summary>
    public static FlashInfo? Find()
    {
        foreach (var drive in DriveInfo.GetDrives())
        {
            try
            {
                if (!drive.IsReady) continue;
                var info = TryRead(drive.RootDirectory.FullName);
                if (info is not null) return info;
            }
            catch { /* erişilemeyen sürücüyü atla */ }
        }
        return null;
    }

    /// <summary>Verilen klasör geçerli bir flash mı? Değilse null.</summary>
    public static FlashInfo? TryRead(string directory)
    {
        try
        {
            var userJson = Path.Combine(directory, "user.json");
            var keyFile = Path.Combine(directory, "key.bin");
            if (!File.Exists(userJson) || !File.Exists(keyFile)) return null;

            using var doc = JsonDocument.Parse(File.ReadAllText(userJson));
            var name = doc.RootElement.TryGetProperty("fullName", out var n) ? n.GetString() : null;
            return new FlashInfo(directory, string.IsNullOrWhiteSpace(name) ? "İmzacı" : name!);
        }
        catch
        {
            return null;
        }
    }
}
