using LE.Application.Contracts.Interfaces.Common;
using MediatR;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane.Support;
namespace LE.Application.Features.ControlPlane.Support;
public sealed record SupportCommand(string Action, Guid? GrantId, SupportRequest? Request) : IRequest<AppResponse<SupportResult>>, INoCacheInvalidation;
