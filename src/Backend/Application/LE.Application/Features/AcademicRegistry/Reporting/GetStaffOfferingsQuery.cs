using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;
using MediatR;

namespace LE.Application.Features.AcademicRegistry.Reporting;

/// <summary>Named AcademicRegistry operation for Reporting, Intake and Grading: the offerings a user lectures or heads the department of, or all of them.</summary>
public sealed record GetStaffOfferingsQuery(string UserId, bool All) : IRequest<AppResponse<IReadOnlyList<OfferingAccessResponse>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Offering access decides what a lecturer may open, so it must follow role and assignment changes immediately.";
}
