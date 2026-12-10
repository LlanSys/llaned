namespace LE.Application.Features.Reporting.Contracts;

public interface IReportPdfRenderer
{
    byte[] Render(ReportDocument document);
}
