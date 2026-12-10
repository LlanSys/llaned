using LE.Infrastructure.Configuration;

namespace LE.Infrastructure.Features.Documents;

/// <summary>Names the tools and says which one a setting picks.</summary>
internal static class DocumentProviders
{
    public const string IronXl = "IronXL";
    public const string IronPdf = "IronPdf";
    public const string IronQr = "IronQr";
    public const string IronZip = "IronZip";

    /// <summary>IronPDF and IronQR are large, so they are in the build only when it was made with IncludeIronTools=true.</summary>
#if IRON_TOOLS
    public const bool HasIronTools = true;
#else
    public const bool HasIronTools = false;
#endif

    public static IReadOnlyList<(string Setting, string? Provider, string BuiltIn, string Iron)> Jobs(DocumentToolSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        return
        [
            ("Documents:Excel:Provider", settings.Excel.Provider, "OpenXml", IronXl),
            ("Documents:Pdf:Provider", settings.Pdf.Provider, "QuestPdf", IronPdf),
            ("Documents:PdfRead:Provider", settings.PdfRead.Provider, "Pdfium", IronPdf),
            ("Documents:QrRead:Provider", settings.QrRead.Provider, "ZXing", IronQr),
            ("Documents:Zip:Provider", settings.Zip.Provider, "BuiltIn", IronZip)
        ];
    }

    public static bool Uses(DocumentProviderSettings job, string provider)
    {
        ArgumentNullException.ThrowIfNull(job);
        return Is(job.Provider, provider);
    }

    public static bool Is(string? value, string provider)
    {
        return string.Equals(value?.Trim(), provider, StringComparison.OrdinalIgnoreCase);
    }
}
