using System.Globalization;
using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Assessment.Common;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.Assessment.Grading;

/// <summary>
/// Named Assessment operation for the grading worker: an exam's targets and the given scheme version. It is a system
/// read with no row-level check; Grading applies its own rules before showing anything. Always live, never cached.
/// </summary>
public sealed record GetMarkingSchemeForGradingQuery(Guid ExamId, int SchemeVersion) : IRequest<AppResponse<MarkingSchemeForGrading>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Grading must use the exact marking scheme version; a stale scheme would produce wrong marks.";
}
