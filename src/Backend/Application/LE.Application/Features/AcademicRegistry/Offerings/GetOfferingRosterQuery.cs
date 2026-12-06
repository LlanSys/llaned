using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Rosters.Dtos;
using MediatR;

namespace LE.Application.Features.AcademicRegistry.Offerings;

/// <summary>Named AcademicRegistry operation for other contexts: the offering's actively enrolled students.</summary>
public sealed record GetOfferingRosterQuery(Guid OfferingId)
    : IRequest<AppResponse<IReadOnlyList<RosterStudentResponse>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "The roster must show enrolments made or withdrawn moments ago, including by background imports.";
}
