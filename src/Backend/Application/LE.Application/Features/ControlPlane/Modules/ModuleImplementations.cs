using LE.SharedKernel.Features.ControlPlane.Modules;

namespace LE.Application.Features.ControlPlane.Modules;
public static class ModuleImplementations
{
    public static bool Contains(string key) => DeployedModuleManifest.Modules.Contains(key);
}
