using IronZip;
using LE.Application.Features.Reporting.Contracts;

namespace LE.Infrastructure.Features.Documents;

/// <summary>Packs files with IronZIP. It adds only files on disk, so they go through a temporary folder that is deleted afterwards.</summary>
internal sealed class IronZipWriter : IZipWriter
{
    public IronZipWriter(string key)
    {
        License.LicenseKey = key;
    }

    public async Task<byte[]> WriteAsync(IReadOnlyList<ZipItem> items, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(items);
        var folder = Directory.CreateTempSubdirectory("llaned-zip-").FullName;

        try
        {
            var target = Path.Combine(folder, "out.zip");
            var sources = Directory.CreateDirectory(Path.Combine(folder, "files")).FullName;

            using (var archive = new IronZipArchive(5))
            {
                foreach (var item in items)
                {
                    // Only the file name, so that nothing is written outside the folder.
                    var path = Path.Combine(sources, Path.GetFileName(item.Name));
                    await File.WriteAllBytesAsync(path, item.Content, cancellationToken).ConfigureAwait(false);
                    archive.Add(path);
                }

                archive.SaveAs(target);
            }

            return await File.ReadAllBytesAsync(target, cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            Directory.Delete(folder, recursive: true);
        }
    }
}
