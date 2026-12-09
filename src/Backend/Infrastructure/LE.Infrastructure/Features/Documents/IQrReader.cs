namespace LE.Infrastructure.Features.Documents;

/// <summary>Finds a QR code on a greyscale page, one byte a pixel.</summary>
internal interface IQrReader
{
    string? Read(byte[] gray, int width, int height);
}
