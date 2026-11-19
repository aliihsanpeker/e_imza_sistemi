using System.IO;
using System.Text.Json;
using EImza.Core.Flash;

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

    /// <summary>
    /// Verilen klasör geçerli bir flash mı? Önce klasörün kendisine, sonra standart
    /// '<see cref="FlashStore.FolderName"/>' alt klasörüne bakar. Değilse null.
    /// </summary>
    public static FlashInfo? TryRead(string directory)
    {
        foreach (var dir in new[] { directory, Path.Combine(directory, FlashStore.FolderName) })
        {
            try
            {
                var userJson = Path.Combine(dir, "user.json");
                var keyFile = Path.Combine(dir, "key.bin");
                if (!File.Exists(userJson) || !File.Exists(keyFile)) continue;

                using var doc = JsonDocument.Parse(File.ReadAllText(userJson));
                var name = doc.RootElement.TryGetProperty("fullName", out var n) ? n.GetString() : null;
                return new FlashInfo(dir, string.IsNullOrWhiteSpace(name) ? "İmzacı" : name!);
            }
            catch { /* bir sonraki adaya geç */ }
        }
        return null;
    }
}
