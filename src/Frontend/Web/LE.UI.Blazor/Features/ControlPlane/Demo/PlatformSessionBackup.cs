using LE.UI.Blazor.Features.IAM.Users.Models;

namespace LE.UI.Blazor.Features.ControlPlane.Demo;

public sealed record PlatformSessionBackup(
    string? AccessToken,
    string? RefreshToken,
    string? SessionId,
    WorkspaceSelectionInfo? Workspace = null);
