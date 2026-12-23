using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;
using MediatR;

namespace LE.Application.Features.AcademicRegistry.Offerings;

/// <summary>
/// Named AcademicRegistry operation for other contexts: the lecturers assigned to an offering. Callers apply their own
/// row-level rules. Always live, never cached.
/// </summary>
public sealed record GetOfferingLecturersQuery(Guid OfferingId) : IRequest<AppResponse<IReadOnlyList<OfferingLecturerResponse>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Who may mark a course must follow assignment changes immediately.";
}
