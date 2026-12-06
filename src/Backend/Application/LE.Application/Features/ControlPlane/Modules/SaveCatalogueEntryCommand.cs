using LE.Application.Contracts.Interfaces.Common;
using MediatR;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane.Modules.Dtos;
namespace LE.Application.Features.ControlPlane.Modules;
public sealed record SaveCatalogueEntryCommand(string ModuleKey, Guid? Id, SaveCatalogueEntryRequest Request, string ActorId) : IRequest<AppResponse<CatalogueEntryResponse>>, INoCacheInvalidation;
