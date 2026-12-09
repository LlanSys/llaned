using LE.Infrastructure.Configuration;
using Microsoft.Extensions.Options;

namespace LE.Infrastructure.Features.Documents;

/// <summary>The Iron suite's key: Documents:Iron:LicenseKey, or IronOCR's when that is empty.</summary>
internal class IronLicense(IOptions<IntakeSettings> intake)
{
    public string Key(DocumentToolSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return string.IsNullOrWhiteSpace(settings.Iron.LicenseKey) ? intake.Value.Extraction.IronOcr.LicenseKey : settings.Iron.LicenseKey;
    }

    public virtual bool IsValid(DocumentToolSettings settings)
    {
        var key = Key(settings);
        return !string.IsNullOrWhiteSpace(key) && IronXL.License.IsValidLicense(key);
    }
}
