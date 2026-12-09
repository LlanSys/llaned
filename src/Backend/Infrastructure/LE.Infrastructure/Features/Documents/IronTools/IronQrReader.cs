using IronQr;
using IronSoftware.Drawing;
using LE.Infrastructure.Features.Intake.Reading;

namespace LE.Infrastructure.Features.Documents.IronTools;

internal sealed class IronQrReader : IQrReader
{
    public IronQrReader(string key)
    {
        License.LicenseKey = key;
    }

    public string? Read(byte[] gray, int width, int height)
    {
        using var image = AnyBitmap.FromBytes(PngEncoder.EncodeGray(gray, width, height));

        // CA2000: QrImageInput.Dispose throws NotImplementedException (IronQR 2026.12.1), so it must not be called.
#pragma warning disable CA2000
        return new QrReader().Read(new QrImageInput(image)).FirstOrDefault()?.Value;
#pragma warning restore CA2000
    }
}
