using System.Buffers.Binary;
using System.IO.Compression;

namespace LE.Infrastructure.Features.Intake.Reading;

/// <summary>
/// Reads the 8-bit greyscale, non-interlaced PNGs that <see cref="PngEncoder"/> writes (all five row filters are
/// handled). Returns null for anything else, so callers can render the page again from the original PDF.
/// </summary>
internal static class GrayPngDecoder
{
    private static readonly byte[] Signature = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A];

    public static GrayImage? TryDecode(byte[] png)
    {
        ArgumentNullException.ThrowIfNull(png);

        if (png.Length < 33 || !png.AsSpan(0, 8).SequenceEqual(Signature))
        {
            return null;
        }

        var width = 0;
        var height = 0;
        using var data = new MemoryStream();
        var offset = 8;

        while (offset + 12 <= png.Length)
        {
            var length = BinaryPrimitives.ReadInt32BigEndian(png.AsSpan(offset, 4));
            var type = System.Text.Encoding.ASCII.GetString(png, offset + 4, 4);

            if (length < 0 || offset + 12 + length > png.Length)
            {
                return null;
            }

            var body = png.AsSpan(offset + 8, length);

            switch (type)
            {
                case "IHDR":
                    width = BinaryPrimitives.ReadInt32BigEndian(body[..4]);
                    height = BinaryPrimitives.ReadInt32BigEndian(body.Slice(4, 4));

                    // 8-bit greyscale, deflate, adaptive filtering, no interlace.
                    if (body[8] != 8 || body[9] != 0 || body[12] != 0 || width <= 0 || height <= 0 || (long)width * height > 100_000_000)
                    {
                        return null;
                    }

                    break;
                case "IDAT":
                    data.Write(body);
                    break;
                case "IEND":
                    return width > 0 ? Inflate(data.ToArray(), width, height) : null;
            }

            offset += 12 + length;
        }

        return null;
    }

    private static GrayImage? Inflate(byte[] compressed, int width, int height)
    {
        var pixels = new byte[width * height];
        var previous = new byte[width];
        var row = new byte[width];
        using var zlib = new ZLibStream(new MemoryStream(compressed), CompressionMode.Decompress);

        for (var y = 0; y < height; y++)
        {
            var filter = zlib.ReadByte();

            if (filter < 0 || ReadExactly(zlib, row) != width)
            {
                return null;
            }

            Unfilter(filter, row, previous);
            row.CopyTo(pixels, y * width);
            (previous, row) = (row, previous);
        }

        return new GrayImage(pixels, width, height);
    }

    private static int ReadExactly(Stream stream, byte[] buffer)
    {
        var total = 0;

        while (total < buffer.Length)
        {
            var read = stream.Read(buffer, total, buffer.Length - total);

            if (read == 0)
            {
                break;
            }

            total += read;
        }

        return total;
    }

    private static void Unfilter(int filter, byte[] row, byte[] previous)
    {
        for (var x = 0; x < row.Length; x++)
        {
            var left = x > 0 ? row[x - 1] : 0;
            var up = previous[x];
            var upLeft = x > 0 ? previous[x - 1] : 0;

            row[x] = filter switch
            {
                1 => (byte)(row[x] + left),
                2 => (byte)(row[x] + up),
                3 => (byte)(row[x] + ((left + up) / 2)),
                4 => (byte)(row[x] + Paeth(left, up, upLeft)),
                _ => row[x]
            };
        }
    }

    private static int Paeth(int left, int up, int upLeft)
    {
        var estimate = left + up - upLeft;
        var toLeft = Math.Abs(estimate - left);
        var toUp = Math.Abs(estimate - up);
        var toUpLeft = Math.Abs(estimate - upLeft);
        return toLeft <= toUp && toLeft <= toUpLeft ? left : toUp <= toUpLeft ? up : upLeft;
    }
}
