using LE.Application.Features.Reporting.Contracts;
using LE.Infrastructure.Features.Reporting;

namespace LE.Infrastructure.Features.Documents.IronTools;

internal sealed class IronPdfReportRenderer : IReportPdfRenderer
{
    public IronPdfReportRenderer(string key)
    {
        IronPdfPages.SetUp(key);
    }

    public byte[] Render(ReportDocument document)
    {
        ArgumentNullException.ThrowIfNull(document);
        return IronPdfPages.Render(ReportHtml.Body(document), MarksheetHtml.Footer(document.Footer), document.Landscape);
    }
}
