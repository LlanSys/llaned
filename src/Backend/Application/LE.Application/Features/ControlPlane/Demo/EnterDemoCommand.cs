using LE.Application.Contracts.Interfaces.Common;
using MediatR;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.IAM.Users.Dtos;
namespace LE.Application.Features.ControlPlane.Demo;
public sealed record EnterDemoCommand(string ActorId, bool ReadOnly = false) : IRequest<AppResponse<LoginResponse>>, INoCacheInvalidation;
