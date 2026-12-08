using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.AcademicRegistry.Reporting;

/// <summary>Named AcademicRegistry operation for Reporting: the courses and programmes that can have their own weights or grade scale.</summary>
public sealed record GetReportingTargetsQuery : IRequest<AppResponse<ReportingTargets>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Settings are changed rarely and must offer courses added moments ago.";
}
