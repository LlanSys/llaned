namespace LE.Infrastructure.Features.Intake.Reading;

/// <summary>Opens script PDFs. Files that are not readable PDFs throw.</summary>
internal interface IScriptPageReader
{
    int CountPages(byte[] pdf);

    /// <summary>The embedded text by page number. Pages that were written on are left out; see <see cref="ScriptMarkup"/>.</summary>
    IReadOnlyDictionary<int, string> ReadText(byte[] pdf, int maxPages);

    /// <summary>
    /// Draws each page in greyscale on white, annotations included: digital ink is how an annotated script carries its
    /// handwriting, so a page drawn without it looks blank.
    /// </summary>
    IReadOnlyList<GrayImage> Render(byte[] pdf, int dpi, int maxPages);
}
