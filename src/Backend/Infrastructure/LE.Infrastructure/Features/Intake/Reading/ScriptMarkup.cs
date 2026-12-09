using UglyToad.PdfPig;
using UglyToad.PdfPig.Annotations;
using UglyToad.PdfPig.Content;

namespace LE.Infrastructure.Features.Intake.Reading;

/// <summary>
/// Finds pages that were written on digitally (pen or tablet ink, typed comments, stamps, filled form fields). Their
/// answers are not in the page text, so they must go to a reader that sees the drawn page. Otherwise a printed booklet
/// would be read from its printed questions alone and graded as blank.
/// </summary>
internal static class ScriptMarkup
{
    public static HashSet<int> Pages(byte[] pdf, int maxPages)
    {
        using var document = PdfDocument.Open(pdf);
        return document.GetPages().Take(maxPages).Where(IsOn).Select(page => page.Number).ToHashSet();
    }

    /// <summary>Links and pop-up notes carry no answer content; any other annotation does.</summary>
    public static bool IsOn(Page page)
    {
        ArgumentNullException.ThrowIfNull(page);
        return page.GetAnnotations().Any(annotation => annotation.Type is not (AnnotationType.Link or AnnotationType.Popup));
    }
}
