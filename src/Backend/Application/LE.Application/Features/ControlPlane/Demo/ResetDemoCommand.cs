using LE.Application.Contracts.Interfaces.Common;
using MediatR;
using LE.SharedKernel.Dtos.Common;
namespace LE.Application.Features.ControlPlane.Demo;
public sealed record ResetDemoCommand(string ActorId) : IRequest<AppResponse<bool>>, INoCacheInvalidation;
