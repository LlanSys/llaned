using LE.Application.Features.Reporting.Common;
using LE.SharedKernel.Features.Reporting.Reports.Dtos;
using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.Reporting.Reports;

/// <summary>The programmes and terms a report can be for.</summary>
public sealed record GetReportChoicesQuery(ReportingActor Actor)
    : IRequest<AppResponse<ReportChoicesResponse>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Permissions decide the answer, so it must follow role changes immediately.";
}
