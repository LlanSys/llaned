namespace LE.SharedKernel.Features.Intake;

public static class IntakeAccess
{
    public const string ModuleKey = "intake";
    public const string View = "intake.view";
    public const string Upload = "intake.upload";
    public const string Resolve = "intake.resolve";
    public const string ManageAll = "intake.manage-all";

    /// <summary>Open, extend and close student submission windows on offerings you lecture.</summary>
    public const string Windows = "intake.windows";
    public const string BatchesPage = "/intake/batches";
    public const string ExceptionsPage = "/intake/exceptions";

    public static IReadOnlyList<string> Permissions { get; } = [View, Upload, Resolve, ManageAll, Windows];
}
