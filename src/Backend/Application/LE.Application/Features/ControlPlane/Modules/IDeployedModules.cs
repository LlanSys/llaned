namespace LE.Application.Features.ControlPlane.Modules;

/// <summary>
/// The modules this deployment provides: those built into it, less any its configuration switches off. A switched-off
/// module cannot be assigned, and workspaces that already have it lose its pages, permissions and APIs. Its data stays.
/// </summary>
public interface IDeployedModules
{
    /// <summary>Built into this deployment but switched off by its configuration.</summary>
    IReadOnlySet<string> SwitchedOff
    {
        get;
    }

    bool Contains(string key);
}
