namespace LE.SharedKernel.Features.IAM.Users;

/// <summary>Error codes a registrar's lecturer invitation can return, so the screen can offer the next step.</summary>
public static class LecturerInvitationErrors
{
    /// <summary>The email belongs to a student account or a student on a class list.</summary>
    public const string Student = "LECTURER_INVITATION_STUDENT";

    /// <summary>Someone in this workspace already has a staff account with the email.</summary>
    public const string ExistingAccount = "LECTURER_INVITATION_EXISTING_ACCOUNT";

    /// <summary>An account with the email was removed; only an administrator can decide about it.</summary>
    public const string RemovedAccount = "LECTURER_INVITATION_REMOVED_ACCOUNT";

    /// <summary>No role is approved for invited lecturers, so the account would have no access.</summary>
    public const string NoRoles = "LECTURER_INVITATION_NO_ROLES";
}
