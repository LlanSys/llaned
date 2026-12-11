namespace LE.SharedKernel.Features.IAM.Users.Dtos;

/// <summary>Whether lecturers a registrar invites get this role.</summary>
public sealed record SetRoleForInvitedLecturersRequest(bool Given);
