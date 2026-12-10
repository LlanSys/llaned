namespace LE.Infrastructure.Configuration;

/// <summary>Documents: the tool for each kind of file. See docs/architecture/document-providers.md.</summary>
public sealed class DocumentToolSettings
{
    public const string SectionName = "Documents";

    public IronDocumentSettings Iron { get; init; } = new();

    /// <summary>OpenXml or IronXL.</summary>
    public DocumentProviderSettings Excel { get; init; } = new();

    /// <summary>QuestPdf or IronPdf, for marksheets and reports.</summary>
    public DocumentProviderSettings Pdf { get; init; } = new();

    /// <summary>Pdfium or IronPdf, for opening scripts.</summary>
    public DocumentProviderSettings PdfRead { get; init; } = new();

    /// <summary>ZXing or IronQr, for the codes on scanned booklets.</summary>
    public DocumentProviderSettings QrRead { get; init; } = new();

    /// <summary>BuiltIn or IronZip, for downloading several marksheets together.</summary>
    public DocumentProviderSettings Zip { get; init; } = new();
}
