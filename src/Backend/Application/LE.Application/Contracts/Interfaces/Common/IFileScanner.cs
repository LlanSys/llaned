namespace LE.Application.Contracts.Interfaces.Common;

/// <summary>Malware scanning for uploaded files. Unavailable means try again later; it never means clean.</summary>
public interface IFileScanner
{
    Task<FileScanResult> ScanAsync(Stream content, long maxBytes, CancellationToken cancellationToken);
}
