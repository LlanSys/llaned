namespace LE.Application.Features.Intake.Common;

/// <summary>
/// The signed-in user for row-level checks: their identifier, whether they hold intake.manage-all, and whether they
/// hold intake.upload, intake.resolve and intake.windows (used only to tell clients which actions to offer; the API
/// enforces them, and opening a student window checks intake.windows again).
/// </summary>
public sealed record IntakeActor(string UserId, bool ManageAll, bool CanUpload = false, bool CanResolve = false, bool CanManageWindows = false);
