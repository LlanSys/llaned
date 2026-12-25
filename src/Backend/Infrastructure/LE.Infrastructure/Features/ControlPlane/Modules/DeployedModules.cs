using System.Collections.Frozen;
using LE.Application.Features.ControlPlane.Modules;
using LE.Infrastructure.Configuration;
using LE.SharedKernel.Features.ControlPlane.Modules;
using Microsoft.Extensions.Options;

namespace LE.Infrastructure.Features.ControlPlane.Modules;

internal sealed class DeployedModules(IOptions<PaymentSettings> payments) : IDeployedModules
{
    public IReadOnlySet<string> SwitchedOff
    {
        get;
    } =
        (payments.Value.Enabled ? Array.Empty<string>() : ["payments"]).ToFrozenSet(StringComparer.OrdinalIgnoreCase);

    public bool Contains(string key)
    {
        return DeployedModuleManifest.Modules.Contains(key) && !SwitchedOff.Contains(key);
    }
}
