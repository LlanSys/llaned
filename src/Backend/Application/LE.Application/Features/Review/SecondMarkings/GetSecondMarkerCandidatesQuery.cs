using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Review.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Review.SecondMarkings.Dtos;
using MediatR;

namespace LE.Application.Features.Review.SecondMarkings;

/// <summary>The course's lecturers, for the lead to choose a second and third marker from.</summary>
public sealed record GetSecondMarkerCandidatesQuery(ReviewActor Actor, Guid BatchReviewId)
    : IRequest<AppResponse<IReadOnlyList<SecondMarkerCandidateResponse>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Lecturer assignments and who marked first change while a batch is reviewed.";
}
