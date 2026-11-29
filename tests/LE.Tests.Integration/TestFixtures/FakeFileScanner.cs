using System.Text;
using LE.Application.Contracts.Interfaces.Common;

namespace LE.Tests.Integration.TestFixtures;

/// <summary>Scanner stand-in for intake tests: content carrying the test marker is unsafe, everything else is clean.</summary>
public sealed class FakeFileScanner : IFileScanner
{
    public const string UnsafeMarker = "%LE-TEST-UNSAFE";

    public async Task<FileScanResult> ScanAsync(Stream content, long maxBytes, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(content);
        using var buffer = new MemoryStream();
        await content.CopyToAsync(buffer, cancellationToken);
        var text = Encoding.Latin1.GetString(buffer.ToArray());
        return text.Contains(UnsafeMarker, StringComparison.Ordinal)
            ? new FileScanResult(FileScanVerdict.Unsafe, "Fake", "1", DateTimeOffset.UtcNow, "unsafe-content")
            : new FileScanResult(FileScanVerdict.Clean, "Fake", "1", DateTimeOffset.UtcNow, "clean");
    }
}
