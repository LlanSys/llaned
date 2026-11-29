namespace LE.Infrastructure.Configuration;

/// <summary>Intake:Extraction:IronOcr. The licence key comes only from user-secrets or a secret store.</summary>
public sealed class IronOcrSettings
{
    public string LicenseKey { get; init; } = string.Empty;

    /// <summary>Handwriting (IronOCR's handwriting reader, the default for exam scripts) or Printed (Tesseract text reading).</summary>
    public string Mode { get; init; } = "Handwriting";

    public bool IsConfigured => !string.IsNullOrWhiteSpace(LicenseKey);
}
