using MediatR;
using Microsoft.AspNetCore.Http;
using LE.Application.Features.ControlPlane.Support;
using LE.Domain.Features.ControlPlane.Contracts;
using LE.Domain.Shared.Contracts.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane;
using LE.SharedKernel.Features.ControlPlane.Support;
namespace LE.Infrastructure.Features.ControlPlane.Support;
internal sealed class GetSupportGrantsHandler(IControlPlaneUnitOfWork plane,ICurrentTenantProvider tenant,IHttpContextAccessor http) : IRequestHandler<GetSupportGrantsQuery,AppResponse<IReadOnlyList<SupportGrantResponse>>>
{
 public async Task<AppResponse<IReadOnlyList<SupportGrantResponse>>> Handle(GetSupportGrantsQuery request,CancellationToken ct) {
 if(request.Platform && !PlatformAccess.IsStaff(http.HttpContext!.User)) return AppResponses.Failure<IReadOnlyList<SupportGrantResponse>>("Platform access is required.");
 var id=tenant.TenantId;var rows=await plane.SupportGrants.ListAsync(q=>q.Where(x=>request.Platform || x.WorkspaceId==id).OrderByDescending(x=>x.CreatedAt).Take(200),ct).ConfigureAwait(false);
 return AppResponses.Success<IReadOnlyList<SupportGrantResponse>>(rows.Select(SupportMapping.ToResponse).ToArray());
 }
}
