using LE.Application.Contracts.Interfaces.Common;
using MediatR;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane.Modules.Dtos;
namespace LE.Application.Features.ControlPlane.Modules;
public sealed record SaveModuleFlagCommand(string ModuleKey, SaveModuleFlagRequest Request, string ActorId) : IRequest<AppResponse<bool>>, INoCacheInvalidation;
