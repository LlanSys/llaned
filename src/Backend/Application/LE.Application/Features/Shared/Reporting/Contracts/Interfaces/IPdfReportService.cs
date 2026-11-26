using LE.SharedKernel.Features.Shared.Reporting.Dtos;

namespace LE.Application.Features.Shared.Reporting.Contracts.Interfaces;

public interface IPdfReportService
{
    PdfReportResponse Generate(PdfReportRequest request);
}
