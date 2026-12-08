using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.Review.Reporting;

/// <summary>
/// Named Review operation for Reporting: an offering's final marks, whether or not students can see them yet. A student
/// with scripts in two batches of one exam has two. Callers apply their own row-level rules.
/// </summary>
public sealed record GetFinalMarksForOfferingQuery(Guid OfferingId) : IRequest<AppResponse<IReadOnlyList<FinalMark>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "A reopened batch's marks must leave marksheets at once.";
}
