using LE.Application.Features.Intake.Contracts;
using LE.Infrastructure.Configuration;
using Microsoft.Extensions.Options;

namespace LE.Infrastructure.Features.Intake.Extraction;

/// <summary>
/// Chooses the extractor for a script. Scripts whose every page has a text layer use PdfText when preferred;
/// everything else uses the configured provider, resolved once from Intake:Extraction:Provider.
/// </summary>
internal sealed class ScriptExtractorRouter(
    IOptions<IntakeSettings> options,
    FakeExtractor fake,
    PdfTextExtractor pdfText,
    IronOcrExtractor ironOcr,
    AzureDocumentIntelligenceExtractor azure,
    TextractExtractor textract) : IScriptExtractor
{
    private readonly IntakeExtractionProvider _provider = Resolve(options.Value.Extraction);

    public string Name => _provider.ToString();

    public Task<ScriptExtractionResult> ExtractAsync(ScriptExtractionInput input, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(input);
        var textLayer = options.Value.Extraction.PreferTextLayer && input.Pages.Count > 0
            && input.Pages.All(page => !string.IsNullOrWhiteSpace(page.TextLayer));

        IScriptExtractor extractor = textLayer ? pdfText : _provider switch
        {
            IntakeExtractionProvider.Fake => fake,
            IntakeExtractionProvider.PdfText => pdfText,
            IntakeExtractionProvider.IronOcr => ironOcr,
            IntakeExtractionProvider.AzureDocumentIntelligence => azure,
            IntakeExtractionProvider.AwsTextract => textract,
            _ => throw new InvalidOperationException($"Unsupported extraction provider '{_provider}'.")
        };

        return extractor.ExtractAsync(input, cancellationToken);
    }

    /// <summary>Auto: IronOCR when licensed, then Azure Document Intelligence, then AWS Textract when enabled and configured, otherwise PdfText.</summary>
    internal static IntakeExtractionProvider Resolve(IntakeExtractionSettings settings)
    {
        if (!Enum.TryParse<IntakeExtractionProvider>(settings.Provider, true, out var provider) || !Enum.IsDefined(provider)
            || int.TryParse(settings.Provider, out _))
        {
            throw new InvalidOperationException(
                $"Intake:Extraction:Provider '{settings.Provider}' is not supported. Supported values: Auto, Fake, PdfText, IronOcr, AzureDocumentIntelligence, AwsTextract.");
        }

        if (provider != IntakeExtractionProvider.Auto)
        {
            return provider;
        }

        return settings.IronOcr.IsConfigured ? IntakeExtractionProvider.IronOcr
            : settings.AzureDocumentIntelligence.IsConfigured ? IntakeExtractionProvider.AzureDocumentIntelligence
            : settings.AwsTextract.IsConfigured ? IntakeExtractionProvider.AwsTextract
            : IntakeExtractionProvider.PdfText;
    }
}
