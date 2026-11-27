using LE.UI.Blazor.Configuration;
using LE.UI.Blazor.Features.Shared.BackendApi;
using Microsoft.Extensions.Options;

namespace LE.UI.Blazor.Features.AcademicRegistry.Common;

/// <summary>Builds academic registry API paths from the configured root and API version.</summary>
internal sealed class AcademicRegistryEndpoints(IOptions<BackendApiSettings> settings)
{
    public string Root { get; } = EndpointFormatter.Format(settings.Value.Endpoints.AcademicRegistry.Root, settings.Value.Version);

    public string Path(string relative)
    {
        return Root.TrimEnd('/') + "/" + relative.TrimStart('/');
    }
}
