using LE.Application.Features.Reporting.Contracts;
using LE.Application.Features.Reporting.Marksheets;
using LE.Infrastructure.Features.Reporting;

namespace LE.Infrastructure.Features.Documents.IronTools;

internal sealed class IronPdfMarksheetRenderer : IMarksheetPdfRenderer
{
    public IronPdfMarksheetRenderer(string key)
    {
        IronPdfPages.SetUp(key);
    }

    public byte[] Render(MarksheetDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        return IronPdfPages.Render(MarksheetHtml.Body(document), MarksheetHtml.Footer(document), landscape: false);
    }
}
