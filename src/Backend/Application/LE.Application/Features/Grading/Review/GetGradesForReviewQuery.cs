using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.Grading.Review;

/// <summary>
/// Named Grading read for Review: the current grade of each script in a batch (optionally only the named scripts) with
/// its answers and criteria. It is a system read with no row-level check; Review applies its own rules.
/// </summary>
public sealed record GetGradesForReviewQuery(Guid BatchId, IReadOnlyCollection<Guid>? ScriptIds = null)
    : IRequest<AppResponse<GradesForReview>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Grades are written by the background worker and decide marks, so reads stay live.";
}
