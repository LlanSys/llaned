namespace LE.SharedKernel.Features.Assessment;

public static class AssessmentAccess
{
    public const string ModuleKey = "assessment";
    public const string View = "exams.view";
    public const string Author = "exams.author";
    public const string Moderate = "exams.moderate";
    public const string Publish = "exams.publish";
    public const string ManageAll = "exams.manage-all";
    public const string ExamsPage = "/assessment/exams";

    public static IReadOnlyList<string> Permissions { get; } = [View, Author, Moderate, Publish, ManageAll];
}
