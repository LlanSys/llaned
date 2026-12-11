namespace LE.UI.Rcl.Features.AcademicRegistry.Common.Services;

/// <summary>
/// A workspace user offered for lecturer or head-of-department selection. <see cref="Invited"/> is true until the
/// person accepts their invitation.
/// </summary>
public sealed record AcademicUser(string Id, string DisplayName, string? Email, bool Invited = false)
{
    public string Label => string.IsNullOrWhiteSpace(Email) ? DisplayName : $"{DisplayName} ({Email})";
}
