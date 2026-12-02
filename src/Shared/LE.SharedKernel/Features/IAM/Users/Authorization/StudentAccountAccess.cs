namespace LE.SharedKernel.Features.IAM.Users.Authorization;

/// <summary>
/// Student accounts as IAM knows them: an automatically assigned role that holds one permission, the claim that
/// names the roster student, and the module whose pages are the only pages a student account may open.
/// </summary>
public static class StudentAccountAccess
{
    public const string RoleName = "Student";
    public const string TemplateKey = "student";
    public const string ModuleKey = "submissions";
    public const string Permission = "submissions.submit";
    public const string StudentIdClaim = "student_id";
    public const string HomePage = "/student";
    public const string SignInPage = "/student/sign-in";
}
