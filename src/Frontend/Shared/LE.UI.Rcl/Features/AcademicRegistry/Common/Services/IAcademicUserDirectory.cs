namespace LE.UI.Rcl.Features.AcademicRegistry.Common.Services;

/// <summary>
/// Host-provided lookup of workspace users for pickers and display names. The registry API stores user
/// identifiers only; this directory is a UI convenience over the host's identity screens.
/// </summary>
public interface IAcademicUserDirectory
{
    /// <summary>False when the signed-in user may not list workspace users.</summary>
    bool CanSearch { get; }

    Task<IReadOnlyList<AcademicUser>> SearchAsync(string? term, CancellationToken cancellationToken);

    /// <summary>Resolves the users it can find; unknown identifiers are left out.</summary>
    Task<IReadOnlyDictionary<string, AcademicUser>> ResolveAsync(IReadOnlyCollection<string> ids, CancellationToken cancellationToken);
}
