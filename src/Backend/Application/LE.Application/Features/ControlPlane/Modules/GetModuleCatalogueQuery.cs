using MediatR;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane.Modules.Dtos;
using LE.Application.Contracts.Interfaces.Common;
namespace LE.Application.Features.ControlPlane.Modules;
public sealed record GetModuleCatalogueQuery(string ModuleKey) : IRequest<AppResponse<IReadOnlyList<CatalogueEntryResponse>>>, ICachableRequest
{
    public string CacheGroup => "module-catalogue";
    public string Discriminator => "GetModuleCatalogueQuery";
    public string? CacheUserId => null;
    public bool IsVersioned => false;
    public bool BypassCache => true;
}
