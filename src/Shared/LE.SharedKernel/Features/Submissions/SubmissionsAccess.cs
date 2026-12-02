using LE.SharedKernel.Features.IAM.Users.Authorization;

namespace LE.SharedKernel.Features.Submissions;

/// <summary>The student submissions module: one permission, held only by the automatic Student role.</summary>
public static class SubmissionsAccess
{
    public const string ModuleKey = StudentAccountAccess.ModuleKey;
    public const string Submit = StudentAccountAccess.Permission;
    public const string StudentPage = StudentAccountAccess.HomePage;
    public const string SignInPage = StudentAccountAccess.SignInPage;
    public const string StudentTemplateKey = StudentAccountAccess.TemplateKey;

    /// <summary>At most this many uploads per student per window; the latest one before the deadline counts.</summary>
    public const int MaxUploadsPerWindow = 10;

    /// <summary>The longest grace period a lecturer can allow after the deadline.</summary>
    public const int MaxGraceMinutes = 120;

    public static IReadOnlyList<string> Permissions { get; } = [Submit];
}
