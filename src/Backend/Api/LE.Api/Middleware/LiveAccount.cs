using LE.Domain.Features.IAM.Users.Enums;

namespace LE.Api.Middleware;

/// <summary>An account's authority as stored now: never taken from a token.</summary>
internal sealed record LiveAccount(
    bool EmailConfirmed,
    bool TwoFactorEnabled,
    AccountKind Kind,
    Guid? StudentId,
    IReadOnlyList<string> RoleNames,
    IReadOnlyList<string> Permissions,
    bool IsPlatformStaff);
