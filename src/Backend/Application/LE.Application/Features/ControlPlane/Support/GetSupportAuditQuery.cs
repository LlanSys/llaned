using MediatR;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane.Support;
using LE.Application.Contracts.Interfaces.Common;
namespace LE.Application.Features.ControlPlane.Support;
public sealed record GetSupportAuditQuery(Guid GrantId, bool Platform = false, int Page = 1, int PageSize = ListPaging.DefaultPageSize)
    : IRequest<AppResponse<SupportAuditPageResponse>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Support access audit is security-sensitive and must always be complete.";
}
