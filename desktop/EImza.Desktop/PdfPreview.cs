using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PDFtoImage;
using SkiaSharp;

namespace EImza.Desktop;

/// <summary>
/// PDF sayfasını WPF'te gösterilebilir bir görüntüye çevirir (PDFtoImage/PDFium).
/// 96 DPI render edilir; böylece 1 DIP = 1 piksel ve PDF puntosuna dönüşüm sabittir.
/// PdfStamper ile aynı koordinat düzeni: sol-üst başlangıç, y aşağı.
/// </summary>
public static class PdfPreview
{
    // 96 DPI render: 72 punto = 96 piksel.
    public const double PointsPerPixel = 72.0 / 96.0;
    public const double PixelsPerPoint = 96.0 / 72.0;

    public static BitmapSource RenderPage(byte[] pdf, int pageIndexZeroBased)
    {
        using var sk = Conversion.ToImage(
            pdf,
            password: null,
            page: pageIndexZeroBased,
            options: new PDFtoImage.RenderOptions { Dpi = 96, BackgroundColor = SKColors.White });

        var bgra = sk.ColorType == SKColorType.Bgra8888 ? sk : sk.Copy(SKColorType.Bgra8888);
        try
        {
            var wb = new WriteableBitmap(bgra.Width, bgra.Height, 96, 96, PixelFormats.Pbgra32, null);
            wb.Lock();
            wb.WritePixels(new Int32Rect(0, 0, bgra.Width, bgra.Height), bgra.GetPixels(), bgra.ByteCount, bgra.RowBytes);
            wb.Unlock();
            wb.Freeze();
            return wb;
        }
        finally
        {
            if (!ReferenceEquals(bgra, sk)) bgra.Dispose();
        }
    }
}
