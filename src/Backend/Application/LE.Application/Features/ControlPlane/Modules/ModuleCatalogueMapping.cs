using LE.Domain.Features.ControlPlane.Modules.Entities;
using LE.SharedKernel.Features.ControlPlane.Modules.Dtos;
using LE.SharedKernel.Features.IAM.Permissions.Dtos;
namespace LE.Application.Features.ControlPlane.Modules;

public static class ModuleCatalogueMapping
{
    public static string PermissionContext(ModuleCatalogueEntry entry)
    {
        return entry.ModuleKey.Equals("payments", StringComparison.OrdinalIgnoreCase) ? "shared" : entry.ModuleKey.Equals("academic-registry", StringComparison.OrdinalIgnoreCase) ? "AcademicRegistry" : entry.ModuleKey.Equals("assessment", StringComparison.OrdinalIgnoreCase) ? "Assessment" : entry.ModuleKey.Equals("intake", StringComparison.OrdinalIgnoreCase) ? "Intake" : entry.ModuleKey.Equals("grading", StringComparison.OrdinalIgnoreCase) ? "Grading" : entry.ModuleKey.Equals("review", StringComparison.OrdinalIgnoreCase) ? "Review" : entry.ModuleKey.Equals("reporting", StringComparison.OrdinalIgnoreCase) ? "Reporting" : entry.ModuleKey.Equals("submissions", StringComparison.OrdinalIgnoreCase) ? "Submissions" : entry.Key.StartsWith("menus.", StringComparison.OrdinalIgnoreCase) ? "platform" : "iam";
    }

    public static PermissionResponse ToPermissionResponse(this ModuleCatalogueEntry x)
    {
        return new(x.Id, x.Key, PermissionContext(x), x.Key.Contains('.') ? x.Key[..x.Key.LastIndexOf('.')] : x.Key, x.Key.Contains('.') ? x.Key[(x.Key.LastIndexOf('.') + 1)..] : "", x.Title, x.IsActive)
        {
            ModuleKey = x.ModuleKey,
            IsStandard = true
        };
    }

    public static CatalogueEntryResponse ToResponse(this ModuleCatalogueEntry x, IDeployedModules deployed)
    {
        ArgumentNullException.ThrowIfNull(deployed);
        var isImplemented = x.Kind != ModuleCatalogueKind.Page
            ? deployed.Contains(x.ModuleKey)
            : !deployed.SwitchedOff.Contains(x.ModuleKey) && (string.IsNullOrEmpty(x.Path) || ModulePageBindings.IsImplemented(x.Path, x.ModuleKey));

        return new(x.Id, x.ModuleKey, x.Key, x.Kind.ToString(), x.Title, x.Path, x.ParentKey, x.Icon, x.Placement, x.DisplayOrder, x.ShowInNavigation, x.PermissionKeys, x.RoleNames, x.FeatureFlag, x.IsActive, isImplemented, x.Version);
    }
}
