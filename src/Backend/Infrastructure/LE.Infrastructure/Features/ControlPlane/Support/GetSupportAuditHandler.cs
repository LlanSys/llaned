using LE.Application.Features.ControlPlane.Support;
using LE.Domain.Features.ControlPlane.Contracts;
using LE.Domain.Shared.Contracts.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane;
using LE.SharedKernel.Features.ControlPlane.Support;
using MediatR;
using Microsoft.AspNetCore.Http;

namespace LE.Infrastructure.Features.ControlPlane.Support;

internal sealed class GetSupportAuditHandler(IControlPlaneUnitOfWork plane, ICurrentTenantProvider tenant, IHttpContextAccessor http)
    : IRequestHandler<GetSupportAuditQuery, AppResponse<SupportAuditPageResponse>>
{
    public async Task<AppResponse<SupportAuditPageResponse>> Handle(GetSupportAuditQuery request, CancellationToken cancellationToken)
    {
        var grant = await plane.SupportGrants.FindByIdAsync(request.GrantId, cancellationToken).ConfigureAwait(false);

        if (grant is null || (request.Platform ? !PlatformAccess.IsStaff(http.HttpContext!.User) : grant.WorkspaceId != tenant.TenantId))
        {
            return AppResponses.NotFound<SupportAuditPageResponse>("Support request not found.");
        }

        var total = await plane.SupportAudit.CountAsync(entry => entry.GrantId == grant.Id, cancellationToken).ConfigureAwait(false);
        var position = ListPaging.Resolve(request.Page, request.PageSize, total);
        var rows = await plane.SupportAudit.ListAsync(query => query.Where(entry => entry.GrantId == grant.Id)
            .OrderByDescending(entry => entry.CreatedAt).ThenByDescending(entry => entry.Id)
            .Skip(position.Skip).Take(position.PageSize)
            .Select(entry => new SupportAuditResponse(entry.CreatedAt, entry.ActorId, entry.Action, entry.StatusCode)), cancellationToken).ConfigureAwait(false);

        return AppResponses.Success(new SupportAuditPageResponse(rows, total, position.Page, position.PageSize));
    }
}
