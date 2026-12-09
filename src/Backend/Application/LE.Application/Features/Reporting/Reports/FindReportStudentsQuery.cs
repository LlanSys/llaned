using LE.Application.Features.Reporting.Common;
using LE.SharedKernel.Features.Reporting.Reports.Dtos;
using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.Reporting.Reports;

/// <summary>Students whose name or registration number contains the text.</summary>
public sealed record FindReportStudentsQuery(ReportingActor Actor, string? Search)
    : IRequest<AppResponse<IReadOnlyList<ReportStudentResponse>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Student details are personal and searches are one-off.";
}
