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
public sealed record GetMarkingSchemeForGradingQuery(Guid ExamId, int SchemeVersion) : IRequest<AppResponse<MarkingSchemeForGrading>>, ICachableRequest
{
    public string CacheGroup => AssessmentCache.Group;
    public string Discriminator => "grading-scheme:" + ExamId.ToString("N") + ":" + SchemeVersion.ToString(CultureInfo.InvariantCulture);
    public string? CacheUserId => null;
    public bool IsVersioned => true;
    public bool BypassCache => true;
}
