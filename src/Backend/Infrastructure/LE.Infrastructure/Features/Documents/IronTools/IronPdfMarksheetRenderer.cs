using IronPdf;
using IronPdf.Engines.Chrome;
using IronPdf.Rendering;
using LE.Application.Features.Reporting.Contracts;
using LE.Application.Features.Reporting.Marksheets;
using LE.Infrastructure.Features.Reporting;
using LE.Infrastructure.Utilities;

namespace LE.Infrastructure.Features.Documents.IronTools;

/// <summary>Marksheets through IronPDF's Chromium. The page is plain HTML: no scripts and nothing fetched.</summary>
internal sealed class IronPdfMarksheetRenderer : IMarksheetPdfRenderer
{
    public IronPdfMarksheetRenderer(string key)
    {
        License.LicenseKey = key;
        Installation.ChromeGpuMode = ChromeGpuModes.Disabled;
        Installation.LinuxAndDockerDependenciesAutoConfig = false;
    }

    public byte[] Render(MarksheetDocument document)
    {
        var renderer = new ChromePdfRenderer();
        renderer.RenderingOptions.PaperSize = PdfPaperSize.A4;
        renderer.RenderingOptions.CssMediaType = PdfCssMediaType.Print;
        renderer.RenderingOptions.EnableJavaScript = false;
        renderer.RenderingOptions.CreatePdfFormsFromHtml = false;
        renderer.RenderingOptions.MarginTop = 12;
        renderer.RenderingOptions.MarginLeft = 12;
        renderer.RenderingOptions.MarginRight = 12;
        renderer.RenderingOptions.MarginBottom = 18;
        renderer.RenderingOptions.HtmlFooter = new HtmlHeaderFooter { HtmlFragment = MarksheetHtml.Footer(document), MaxHeight = 12 };

        // IronPDF carries its own PDFium; see NativePdfLock.
        lock (NativePdfLock.Instance)
        {
            using var pdf = renderer.RenderHtmlAsPdf(MarksheetHtml.Body(document));
            return pdf.BinaryData;
        }
    }
}
