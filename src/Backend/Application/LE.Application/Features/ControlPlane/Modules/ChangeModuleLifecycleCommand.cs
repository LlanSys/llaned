using LE.Application.Contracts.Interfaces.Common;
using MediatR;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane.Modules.Dtos;
namespace LE.Application.Features.ControlPlane.Modules;
public sealed record ChangeModuleLifecycleCommand(Guid Id, ModuleLifecycleRequest Request, string ActorId) : IRequest<AppResponse<ModuleResponse>>, INoCacheInvalidation;
