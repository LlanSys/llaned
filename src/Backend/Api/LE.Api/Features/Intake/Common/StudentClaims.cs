using System.Security.Claims;
using LE.Application.Features.Intake.Common;
using LE.SharedKernel.Features.IAM.Users.Authorization;

namespace LE.Api.Features.Intake.Common;

internal static class StudentClaims
{
    /// <summary>The student behind a student account, from its live student_id claim; null for any other account.</summary>
    public static StudentActor? Actor(ClaimsPrincipal user)
    {
        var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
        var studentId = user.FindFirstValue(StudentAccountAccess.StudentIdClaim);
        return string.IsNullOrWhiteSpace(userId) || !Guid.TryParse(studentId, out var id) || id == Guid.Empty ? null : new StudentActor(userId, id);
    }
}
