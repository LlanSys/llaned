namespace LE.Application.Features.Grading.Common;

/// <summary>
/// The signed-in user for row-level checks: their identifier, whether they hold grading.manage-all, and whether they
/// hold grading.run (used only to tell clients which actions to offer; the API enforces it).
/// </summary>
public sealed record GradingActor(string UserId, bool ManageAll, bool CanRun = false);
