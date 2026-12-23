using LE.Application.Features.ControlPlane.Support;
using LE.Domain.Features.ControlPlane.Contracts;
using LE.Domain.Shared.Contracts.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane;
using LE.SharedKernel.Features.ControlPlane.Support;
using MediatR;
using Microsoft.AspNetCore.Http;

namespace LE.Infrastructure.Features.ControlPlane.Support;

internal sealed class GetSupportGrantsHandler(IControlPlaneUnitOfWork plane, ICurrentTenantProvider tenant, IHttpContextAccessor http)
    : IRequestHandler<GetSupportGrantsQuery, AppResponse<SupportGrantPageResponse>>
{
    public async Task<AppResponse<SupportGrantPageResponse>> Handle(GetSupportGrantsQuery request, CancellationToken cancellationToken)
    {
        if (request.Platform && !PlatformAccess.IsStaff(http.HttpContext!.User))
        {
            return AppResponses.Failure<SupportGrantPageResponse>("Platform access is required.");
        }

        var workspaceId = tenant.TenantId;
        var total = await plane.SupportGrants.CountAsync(grant => request.Platform || grant.WorkspaceId == workspaceId, cancellationToken).ConfigureAwait(false);
        var position = ListPaging.Resolve(request.Page, request.PageSize, total);
        var rows = await plane.SupportGrants.ListAsync(query => query.Where(grant => request.Platform || grant.WorkspaceId == workspaceId)
            .OrderByDescending(grant => grant.CreatedAt).ThenByDescending(grant => grant.Id)
            .Skip(position.Skip).Take(position.PageSize), cancellationToken).ConfigureAwait(false);

        return AppResponses.Success(new SupportGrantPageResponse(rows.Select(SupportMapping.ToResponse).ToArray(), total, position.Page, position.PageSize));
    }
}
