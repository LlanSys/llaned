namespace LE.SharedKernel.Features.Grading;

public static class GradingAccess
{
    public const string ModuleKey = "grading";
    public const string View = "grading.view";
    public const string Run = "grading.run";
    public const string ManageAll = "grading.manage-all";
    public const string RunsPage = "/grading/runs";

    public static IReadOnlyList<string> Permissions { get; } = [View, Run, ManageAll];
}
