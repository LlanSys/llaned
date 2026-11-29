using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.ControlPlane.Kyc.Contracts;
using LE.Infrastructure.Configuration;
using LE.Infrastructure.Contracts.Implementations.Common.Scanning;

namespace LE.Infrastructure.Features.ControlPlane.Kyc;

/// <summary>KYC evidence scanning. Delegates to the shared ClamAV scanner with the KYC safety settings and size bound.</summary>
internal sealed class ClamAvKycDocumentScanner(
    IOptions<KycDocumentSafetySettings> options,
    IOptions<KycDocumentStorageSettings> storageOptions,
    TimeProvider clock,
    ILogger<ClamAvKycDocumentScanner> logger) : IKycDocumentScanner
{
    private readonly ClamAvFileScanner _scanner = new(Connection(options.Value), clock, logger);

    public async Task<KycScanResult> ScanAsync(Stream content, CancellationToken cancellationToken)
    {
        var result = await _scanner.ScanAsync(content, storageOptions.Value.MaxFileBytes, cancellationToken).ConfigureAwait(false);
        var verdict = result.Verdict switch
        {
            FileScanVerdict.Clean => KycScanVerdict.Clean,
            FileScanVerdict.Unsafe => KycScanVerdict.Unsafe,
            FileScanVerdict.Blocked => KycScanVerdict.Blocked,
            _ => KycScanVerdict.Unavailable
        };

        return new KycScanResult(verdict, result.Engine, result.Definitions, result.DefinitionsAt, result.ReasonCode);
    }

    internal static ClamAvConnection Connection(KycDocumentSafetySettings settings)
    {
        return new ClamAvConnection(settings.Host, settings.Port, settings.UseTls, settings.TimeoutSeconds, settings.MaxDefinitionsAgeHours);
    }
}
