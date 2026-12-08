using LE.Application.Features.Reporting.Marksheets;

namespace LE.Application.Features.Reporting.Contracts;

public interface IMarksheetPdfRenderer
{
    byte[] Render(MarksheetDocument document);
}
