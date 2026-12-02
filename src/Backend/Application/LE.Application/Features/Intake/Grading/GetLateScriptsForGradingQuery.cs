using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.Intake.Grading;

/// <summary>Named Intake read for Grading: the scripts in a batch that students uploaded late, so run and script pages can say so.</summary>
public sealed record GetLateScriptsForGradingQuery(Guid BatchId) : IRequest<AppResponse<IReadOnlyList<Guid>>>, ICachableRequest
{
    public string CacheGroup => "intake";
    public string Discriminator => "late-scripts:" + BatchId.ToString("N");
    public string? CacheUserId => null;
    public bool IsVersioned => true;
    public bool BypassCache => true;
}
