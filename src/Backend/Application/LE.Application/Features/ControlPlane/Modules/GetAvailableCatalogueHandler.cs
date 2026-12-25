using MediatR;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane.Modules.Dtos;
namespace LE.Application.Features.ControlPlane.Modules;

internal sealed class GetAvailableCatalogueHandler(IEffectiveModulePolicy policy, IDeployedModules deployed) : IRequestHandler<GetAvailableCatalogueQuery, AppResponse<IReadOnlyList<CatalogueEntryResponse>>>
{
    public async Task<AppResponse<IReadOnlyList<CatalogueEntryResponse>>> Handle(GetAvailableCatalogueQuery request, CancellationToken cancellationToken)
    {
        var access = await policy.GetAsync(cancellationToken).ConfigureAwait(false);
        return AppResponses.Success<IReadOnlyList<CatalogueEntryResponse>>(access.Catalogue.Where(access.EntryAvailable).Select(x => x.ToResponse(deployed)).ToArray());
    }
}
