using LE.Application.Contracts.Interfaces.Common;
using MediatR;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.IAM.Users.Dtos;
using LE.SharedKernel.Features.ControlPlane.Modules.Dtos;
namespace LE.Application.Features.ControlPlane.Modules;
public sealed record ApplyRoleTemplateCommand(ApplyRoleTemplateRequest Request) : IRequest<AppResponse<AdminRoleListResponse>>, INoCacheInvalidation;
