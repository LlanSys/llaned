using System.ComponentModel.DataAnnotations;

namespace LE.Infrastructure.Configuration;

/// <summary>
/// Intake:Extraction. Provider is Auto, Fake, PdfText, IronOcr, AzureDocumentIntelligence or AwsTextract. Auto uses IronOCR
/// when its licence key is configured, then Azure Document Intelligence, then AWS Textract when enabled and configured,
/// otherwise PdfText.
/// Scripts whose every page has a text layer use PdfText when PreferTextLayer is true.
/// </summary>
public sealed class IntakeExtractionSettings
{
    [Required]
    public string Provider { get; init; } = "Auto";

    public bool PreferTextLayer { get; init; } = true;

    [Range(1, 500)]
    public int MaxPagesPerScript { get; init; } = 40;

    [Range(1, 1_000_000)]
    public int MaxPagesPerBatch { get; init; } = 20_000;

    [Range(0.0, 1.0)]
    public decimal LowConfidenceThreshold { get; init; } = 0.6m;

    [Range(100, 400)]
    public int RenderDpi { get; init; } = 200;

    public IronOcrSettings IronOcr { get; init; } = new();

    public AzureDocumentIntelligenceSettings AzureDocumentIntelligence { get; init; } = new();

    public AwsTextractSettings AwsTextract { get; init; } = new();

    public FakeExtractorSettings Fake { get; init; } = new();
}
