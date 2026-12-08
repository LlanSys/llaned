using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.Grading.Review;

/// <summary>Named Grading read for Review: one grade by its id, even when a newer grade has replaced it.</summary>
public sealed record GetGradeForReviewQuery(Guid GradeId) : IRequest<AppResponse<GradeForReview>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Grades are access-controlled student work and decide marks, so reads stay live.";
}
