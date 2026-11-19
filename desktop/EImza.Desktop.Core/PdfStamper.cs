using PdfSharp.Drawing;
using PdfSharp.Pdf;
using PdfSharp.Pdf.IO;
using SkiaSharp;

namespace EImza.Desktop.Core;

/// <summary>PDF sayfasının belirtilen konumuna görsel imzayı basar (nihai PDF üretir).</summary>
/// <remarks>Koordinatlar PDF puntosu (1/72 inch), başlangıç sol-üst, y aşağı.</remarks>
public record SignaturePlacement(int PageNumber, double X, double Y, double Width, double Height);

public static class PdfStamper
{
    /// <summary>PDF'in sayfa sayısını döndürür (önizleme/gezinme için).</summary>
    public static int GetPageCount(byte[] pdfBytes)
    {
        using var ms = new MemoryStream(pdfBytes);
        using var doc = PdfReader.Open(ms, PdfDocumentOpenMode.Import);
        return doc.PageCount;
    }

    public static byte[] Stamp(byte[] pdfBytes, byte[] imageBytes, SignaturePlacement placement)
    {
        // İmza görselini olduğu gibi (şeffaflığıyla) göm — PdfSharp 6 PNG alfa kanalını destekler.
        // Yalnızca gerekli hazırlık: PNG değilse PNG'ye çevir (alfa korunur), böylece belgenin
        // üstüne beyaz kutu binmez, sadece mürekkep görünür.
        var png = EnsurePng(imageBytes);

        using var input = new MemoryStream(pdfBytes);
        // Modify modu TÜM sayfaları korur; yalnızca ilgili sayfaya imza eklenir.
        var doc = PdfReader.Open(input, PdfDocumentOpenMode.Modify);

        if (placement.PageNumber < 1 || placement.PageNumber > doc.PageCount)
            throw new ArgumentOutOfRangeException(nameof(placement), "Geçersiz sayfa numarası.");

        var page = doc.Pages[placement.PageNumber - 1];
        using (var gfx = XGraphics.FromPdfPage(page, XGraphicsPdfPageOptions.Append))
        using (var imgStream = new MemoryStream())
        {
            imgStream.Write(png, 0, png.Length);
            imgStream.Position = 0;
            var img = XImage.FromStream(imgStream);

            // En-boy oranını koru: imzayı yerleştirme kutusuna sığdır ve kutuda ortala
            // (kutuya zorla gerdirince imza çarpık/kötü görünüyordu).
            double iw = img.PixelWidth, ih = img.PixelHeight;
            if (iw < 1 || ih < 1) { iw = placement.Width; ih = placement.Height; }
            var scale = Math.Min(placement.Width / iw, placement.Height / ih);
            var dw = iw * scale;
            var dh = ih * scale;
            var dx = placement.X + (placement.Width - dw) / 2;
            var dy = placement.Y + (placement.Height - dh) / 2;

            gfx.DrawImage(img, dx, dy, dw, dh);
        }

        using var output = new MemoryStream();
        doc.Save(output);
        return output.ToArray();
    }

    /// <summary>Görseli PNG'ye normalize eder; alfa (şeffaflık) varsa korunur.</summary>
    private static byte[] EnsurePng(byte[] imageBytes)
    {
        using var src = SKBitmap.Decode(imageBytes)
            ?? throw new InvalidOperationException("Görsel imza çözümlenemedi (desteklenmeyen biçim).");
        using var image = SKImage.FromBitmap(src);
        using var data = image.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }
}
