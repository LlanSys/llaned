using SkiaSharp;

namespace LE.Infrastructure.Features.Intake.Reading;

internal static class GrayBitmap
{
    /// <summary>
    /// Luminance of each pixel, composited onto white. Pages are rendered on a white background, so alpha is normally
    /// opaque; compositing keeps any transparent area white. Rows may be padded, so each row starts at RowBytes.
    /// </summary>
    public static GrayImage From(SKBitmap bitmap)
    {
        ArgumentNullException.ThrowIfNull(bitmap);
        using var bgra = bitmap.ColorType == SKColorType.Bgra8888 ? null : bitmap.Copy(SKColorType.Bgra8888);
        var source = bgra ?? bitmap;
        var pixels = source.GetPixelSpan();
        var width = source.Width;
        var gray = new byte[width * source.Height];

        for (var y = 0; y < source.Height; y++)
        {
            var row = y * source.RowBytes;

            for (var x = 0; x < width; x++)
            {
                var offset = row + (x * 4);
                var alpha = pixels[offset + 3];
                var luminance = (pixels[offset + 2] * 299 + pixels[offset + 1] * 587 + pixels[offset] * 114) / 1000;
                gray[(y * width) + x] = (byte)((luminance * alpha + 255 * (255 - alpha)) / 255);
            }
        }

        return new GrayImage(gray, width, source.Height);
    }
}
