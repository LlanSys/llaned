namespace LE.Application.Features.Reporting.Contracts;

/// <summary>Packs files into one ZIP. Names must differ and hold no folders.</summary>
public interface IZipWriter
{
    Task<byte[]> WriteAsync(IReadOnlyList<ZipItem> items, CancellationToken cancellationToken);
}
