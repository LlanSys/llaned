using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.AcademicRegistry.Reporting;

/// <summary>Named AcademicRegistry operation for Reporting: an offering's faculty, department and actively enrolled students.</summary>
public sealed record GetOfferingForReportingQuery(Guid OfferingId) : IRequest<AppResponse<OfferingForReporting>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "A marksheet must list students enrolled or withdrawn moments ago.";
}
