using LE.Application.Contracts.Interfaces.Common;
using MediatR;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Shared.Dashboard;

namespace LE.Application.Features.Shared.WorkTasks;

public sealed record AssignDashboardTaskCommand(AssignDashboardTaskRequest Request, bool CanAssignOthers) : IRequest<AppResponse<bool>>, INoCacheInvalidation;
