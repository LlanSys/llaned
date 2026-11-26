using MediatR;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane.Modules.Dtos;
using LE.Application.Contracts.Interfaces.Common;
namespace LE.Application.Features.ControlPlane.Modules;
public sealed record GetModuleFlagsQuery(string ModuleKey) : IRequest<AppResponse<IReadOnlyList<ModuleFlagResponse>>>, ICachableRequest
{
    public string CacheGroup => "module-catalogue";
    public string Discriminator => "GetModuleFlagsQuery";
    public string? CacheUserId => null;
    public bool IsVersioned => false;
    public bool BypassCache => true;
}
