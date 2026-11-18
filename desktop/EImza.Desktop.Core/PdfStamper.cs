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
    public static byte[] Stamp(byte[] pdfBytes, byte[] imageBytes, SignaturePlacement placement)
    {
        // İmza görselini güvenilir biçimde gömmek için beyaz zemine düzleştirip JPEG'e çevir.
        // (PdfSharp şeffaf PNG'yi desteklemez; imza alanı genelde boş olduğundan beyaz zemin sorun olmaz.)
        var jpeg = FlattenToJpeg(imageBytes);

        using var input = new MemoryStream(pdfBytes);
        var doc = PdfReader.Open(input, PdfDocumentOpenMode.Modify);

        if (placement.PageNumber < 1 || placement.PageNumber > doc.PageCount)
            throw new ArgumentOutOfRangeException(nameof(placement), "Geçersiz sayfa numarası.");

        var page = doc.Pages[placement.PageNumber - 1];
        using (var gfx = XGraphics.FromPdfPage(page, XGraphicsPdfPageOptions.Append))
        using (var imgStream = new MemoryStream()) // publiclyVisible tampon: PdfSharp GetBuffer() çağırabilsin
        {
            imgStream.Write(jpeg, 0, jpeg.Length);
            imgStream.Position = 0;
            var img = XImage.FromStream(imgStream);
            gfx.DrawImage(img, placement.X, placement.Y, placement.Width, placement.Height);
        }

        using var output = new MemoryStream();
        doc.Save(output);
        return output.ToArray();
    }

    private static byte[] FlattenToJpeg(byte[] imageBytes)
    {
        using var src = SKBitmap.Decode(imageBytes)
            ?? throw new InvalidOperationException("Görsel imza çözümlenemedi (desteklenmeyen biçim).");
        using var flat = new SKBitmap(src.Width, src.Height, SKColorType.Rgba8888, SKAlphaType.Opaque);
        using (var canvas = new SKCanvas(flat))
        {
            canvas.Clear(SKColors.White);
            canvas.DrawBitmap(src, 0, 0);
        }
        using var image = SKImage.FromBitmap(flat);
        using var data = image.Encode(SKEncodedImageFormat.Jpeg, 92);
        return data.ToArray();
    }
}
