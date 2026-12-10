using System.IO.Compression;
using LE.Application.Features.Reporting.Contracts;

namespace LE.Infrastructure.Features.Documents;

/// <summary>Packs files with System.IO.Compression.</summary>
internal sealed class BuiltInZipWriter : IZipWriter
{
    public Task<byte[]> WriteAsync(IReadOnlyList<ZipItem> items, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(items);
        using var stream = new MemoryStream();

        using (var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true))
        {
            foreach (var item in items)
            {
                using var entry = archive.CreateEntry(item.Name).Open();
                entry.Write(item.Content);
            }
        }

        return Task.FromResult(stream.ToArray());
    }
}
