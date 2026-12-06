using LE.Application.Contracts.Interfaces.Common;
using MediatR;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane.Tenants.Dtos;
namespace LE.Application.Features.ControlPlane.Tenants.Commands;
public sealed record InitializeWorkspaceCommand(Guid TenantId, InitializeWorkspaceRequest Request, string ActorId) : IRequest<AppResponse<WorkspaceSetupResponse>>, INoCacheInvalidation;
