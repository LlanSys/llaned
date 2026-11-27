namespace LE.SharedKernel.Features.IAM.Users.Dtos;

/// <summary>Minimal staff directory entry: an active workspace account's identifier, name and email only.</summary>
public sealed record DirectoryUserResponse(string Id, string DisplayName, string? Email);
