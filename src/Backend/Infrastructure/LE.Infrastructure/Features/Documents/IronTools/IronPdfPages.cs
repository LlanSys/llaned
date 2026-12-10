using IronPdf;
using IronPdf.Engines.Chrome;
using IronPdf.Rendering;
using LE.Infrastructure.Utilities;

namespace LE.Infrastructure.Features.Documents.IronTools;

/// <summary>Prints pages through IronPDF's Chromium. The page is plain HTML: no scripts and nothing fetched.</summary>
internal static class IronPdfPages
{
    public static void SetUp(string key)
    {
        License.LicenseKey = key;
        Installation.ChromeGpuMode = ChromeGpuModes.Disabled;
        Installation.LinuxAndDockerDependenciesAutoConfig = false;
    }

    public static byte[] Render(string body, string footer, bool landscape)
    {
        var renderer = new ChromePdfRenderer();
        renderer.RenderingOptions.PaperSize = PdfPaperSize.A4;
        renderer.RenderingOptions.PaperOrientation = landscape ? PdfPaperOrientation.Landscape : PdfPaperOrientation.Portrait;
        renderer.RenderingOptions.CssMediaType = PdfCssMediaType.Print;
        renderer.RenderingOptions.EnableJavaScript = false;
        renderer.RenderingOptions.CreatePdfFormsFromHtml = false;
        renderer.RenderingOptions.MarginTop = 12;
        renderer.RenderingOptions.MarginLeft = 12;
        renderer.RenderingOptions.MarginRight = 12;
        renderer.RenderingOptions.MarginBottom = 18;
        renderer.RenderingOptions.HtmlFooter = new HtmlHeaderFooter { HtmlFragment = footer, MaxHeight = 12 };

        // IronPDF carries its own PDFium; see NativePdfLock.
        lock (NativePdfLock.Instance)
        {
            using var pdf = renderer.RenderHtmlAsPdf(body);
            return pdf.BinaryData;
        }
    }
}
