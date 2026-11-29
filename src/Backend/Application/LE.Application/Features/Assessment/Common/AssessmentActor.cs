namespace LE.Application.Features.Assessment.Common;

/// <summary>The signed-in user for row-level checks: their identifier and whether they hold exams.manage-all.</summary>
public sealed record AssessmentActor(string UserId, bool ManageAll);
