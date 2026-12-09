using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.AcademicRegistry.Reporting;

/// <summary>Named AcademicRegistry operation for Reporting: the programmes and terms a report can be for, newest term first.</summary>
public sealed record GetReportChoicesForReportingQuery : IRequest<AppResponse<ReportChoicesForReporting>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "A report must offer terms and programmes added moments ago.";
}
