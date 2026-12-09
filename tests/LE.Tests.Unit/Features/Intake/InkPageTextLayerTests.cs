using System.Globalization;
using System.Text;
using LE.Infrastructure.Features.Documents;
using LE.Infrastructure.Features.Intake.Reading;

namespace LE.Tests.Unit.Features.Intake;

/// <summary>
/// A printed booklet written on with a pen or tablet keeps its printed text layer, but the answers are ink
/// annotations. Such a page must not count as a text-layer page, or the text reader would see only the printed
/// questions and the script would be graded as blank.
/// </summary>
[Collection(LE.Tests.Unit.TestFixtures.NativePdfCollection.Name)]
public class InkPageTextLayerTests
{
    private protected virtual IScriptPageReader Pages { get; } = new PdfiumPageReader();

    [Fact]
    public void APrintedPageWithInkReportsNoTextLayer()
    {
        var page = Assert.Single(new ScriptPdfReader(Pages, new ZXingQrReader()).Read(PrintedPage(withInk: true), 72, 40));

        Assert.Null(page.TextLayer);
    }

    [Fact]
    public void APrintedPageWithoutInkKeepsItsTextLayer()
    {
        var page = Assert.Single(new ScriptPdfReader(Pages, new ZXingQrReader()).Read(PrintedPage(withInk: false), 72, 40));

        Assert.Contains("Define a stable sorting algorithm", page.TextLayer, StringComparison.Ordinal);
    }

    /// <summary>A 300 x 200 point page with one printed line, and optionally an ink annotation drawn below it.</summary>
    private static byte[] PrintedPage(bool withInk)
    {
        const string text = "BT /F1 12 Tf 20 160 Td (1 Define a stable sorting algorithm.) Tj ET";
        const string ink = "0 0 0 RG 3 w 20 100 m 280 100 l S";
        var annots = withInk ? " /Annots [6 0 R]" : string.Empty;
        var objects = new List<string>
        {
            "<< /Type /Catalog /Pages 2 0 R >>",
            "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
            $"<< /Type /Page /Parent 2 0 R /MediaBox [0 0 300 200] /Resources << /Font << /F1 5 0 R >> >> /Contents 4 0 R{annots} >>",
            $"<< /Length {text.Length} >>\nstream\n{text}\nendstream",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>",
            "<< /Type /Annot /Subtype /Ink /Rect [0 0 300 200] /F 4 /C [0 0 0] /InkList [[20 100 280 100]] /AP << /N 7 0 R >> >>",
            $"<< /Type /XObject /Subtype /Form /BBox [0 0 300 200] /Length {ink.Length} >>\nstream\n{ink}\nendstream"
        };

        var builder = new StringBuilder("%PDF-1.7\n");
        var offsets = new List<int>();

        for (var index = 0; index < objects.Count; index++)
        {
            offsets.Add(Encoding.ASCII.GetByteCount(builder.ToString()));
            builder.Append(CultureInfo.InvariantCulture, $"{index + 1} 0 obj\n{objects[index]}\nendobj\n");
        }

        var xref = Encoding.ASCII.GetByteCount(builder.ToString());
        builder.Append(CultureInfo.InvariantCulture, $"xref\n0 {objects.Count + 1}\n0000000000 65535 f \n");

        foreach (var offset in offsets)
        {
            builder.Append(CultureInfo.InvariantCulture, $"{offset:D10} 00000 n \n");
        }

        builder.Append(CultureInfo.InvariantCulture, $"trailer\n<< /Size {objects.Count + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        return Encoding.ASCII.GetBytes(builder.ToString());
    }
}
