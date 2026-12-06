using MediatR;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane.Modules.Dtos;
using LE.Application.Contracts.Interfaces.Common;
namespace LE.Application.Features.ControlPlane.Modules;
public sealed record GetModuleCatalogueQuery(string ModuleKey) : IRequest<AppResponse<IReadOnlyList<CatalogueEntryResponse>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Operator configuration must reflect catalogue edits immediately.";
}
