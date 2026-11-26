namespace LE.SharedKernel.Features.IAM.Permissions.Dtos;

public sealed record UpdateRolePermissionsRequest(IReadOnlyList<string> PermissionKeys);
