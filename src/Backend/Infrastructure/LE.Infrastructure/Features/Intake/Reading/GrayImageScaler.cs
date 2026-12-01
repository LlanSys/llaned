namespace LE.Infrastructure.Features.Intake.Reading;

/// <summary>Shrinks a greyscale image so its long edge is at most a limit, averaging the source pixels under each target pixel.</summary>
internal static class GrayImageScaler
{
    public static GrayImage FitWithin(GrayImage image, int maxEdge)
    {
        ArgumentNullException.ThrowIfNull(image);
        var longEdge = Math.Max(image.Width, image.Height);

        if (maxEdge <= 0 || longEdge <= maxEdge)
        {
            return image;
        }

        var scale = (double)maxEdge / longEdge;
        var width = Math.Max(1, (int)Math.Round(image.Width * scale));
        var height = Math.Max(1, (int)Math.Round(image.Height * scale));
        var pixels = new byte[width * height];

        for (var y = 0; y < height; y++)
        {
            var top = y * image.Height / height;
            var bottom = Math.Max(top + 1, (y + 1) * image.Height / height);

            for (var x = 0; x < width; x++)
            {
                var left = x * image.Width / width;
                var right = Math.Max(left + 1, (x + 1) * image.Width / width);
                long sum = 0;

                for (var sy = top; sy < bottom; sy++)
                {
                    var rowStart = sy * image.Width;

                    for (var sx = left; sx < right; sx++)
                    {
                        sum += image.Pixels[rowStart + sx];
                    }
                }

                pixels[(y * width) + x] = (byte)(sum / ((bottom - top) * (right - left)));
            }
        }

        return new GrayImage(pixels, width, height);
    }
}
