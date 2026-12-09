using System.Globalization;
using System.Text;
using LE.Infrastructure.Features.Intake.Reading;

namespace LE.Tests.Unit.Features.Intake;

/// <summary>
/// Scripts edited with a pen or tablet carry their handwriting as ink annotations, not page content. They must be
/// rendered, or the handwriting reader sees blank answer lines.
/// </summary>
[Collection(LE.Tests.Unit.TestFixtures.NativePdfCollection.Name)]
public class InkAnnotationRenderingTests
{
    private protected virtual IScriptPageReader Pages { get; } = new PdfiumPageReader();

    [Fact]
    public void InkAnnotationsAreDrawnOnTheRenderedPage()
    {
        var pdf = PageWithOnlyAnInkStroke();

        var (gray, width, height) = Assert.Single(Pages.Render(pdf, 72, 40));

        // The stroke runs across y = 100 from the top (page y = 100 of 200); the page content itself is empty.
        var row = height / 2;
        var dark = Enumerable.Range(width / 4, width / 2).Count(x => gray[(row * width) + x] < 128);
        Assert.True(dark > width / 4, $"Expected the ink stroke to be drawn; found {dark} dark pixels on its row.");
        Assert.All(Enumerable.Range(0, width), x => Assert.True(gray[(10 * width) + x] > 200));
    }

    /// <summary>A 200 x 200 point page with no content and one ink annotation (with its appearance stream) drawing a thick line.</summary>
    private static byte[] PageWithOnlyAnInkStroke()
    {
        const string appearance = "0 0 0 RG 8 w 20 100 m 180 100 l S";
        var objects = new[]
        {
            "<< /Type /Catalog /Pages 2 0 R >>",
            "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 200 200] /Contents 4 0 R /Annots [5 0 R] >>",
            "<< /Length 0 >>\nstream\n\nendstream",
            "<< /Type /Annot /Subtype /Ink /Rect [0 0 200 200] /F 4 /C [0 0 0] /BS << /W 8 >> /InkList [[20 100 180 100]] /AP << /N 6 0 R >> >>",
            $"<< /Type /XObject /Subtype /Form /BBox [0 0 200 200] /Length {appearance.Length} >>\nstream\n{appearance}\nendstream"
        };

        var builder = new StringBuilder("%PDF-1.7\n");
        var offsets = new List<int>();

        for (var index = 0; index < objects.Length; index++)
        {
            offsets.Add(Encoding.ASCII.GetByteCount(builder.ToString()));
            builder.Append(CultureInfo.InvariantCulture, $"{index + 1} 0 obj\n{objects[index]}\nendobj\n");
        }

        var xref = Encoding.ASCII.GetByteCount(builder.ToString());
        builder.Append(CultureInfo.InvariantCulture, $"xref\n0 {objects.Length + 1}\n0000000000 65535 f \n");

        foreach (var offset in offsets)
        {
            builder.Append(CultureInfo.InvariantCulture, $"{offset:D10} 00000 n \n");
        }

        builder.Append(CultureInfo.InvariantCulture, $"trailer\n<< /Size {objects.Length + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        return Encoding.ASCII.GetBytes(builder.ToString());
    }
}
