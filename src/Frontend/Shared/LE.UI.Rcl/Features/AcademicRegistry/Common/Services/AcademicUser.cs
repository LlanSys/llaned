namespace LE.UI.Rcl.Features.AcademicRegistry.Common.Services;

/// <summary>A workspace user offered for lecturer or head-of-department selection.</summary>
public sealed record AcademicUser(string Id, string DisplayName, string? Email)
{
    public string Label => string.IsNullOrWhiteSpace(Email) ? DisplayName : $"{DisplayName} ({Email})";
}
