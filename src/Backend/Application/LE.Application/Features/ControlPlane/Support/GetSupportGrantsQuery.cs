using MediatR;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane.Support;
using LE.Application.Contracts.Interfaces.Common;
namespace LE.Application.Features.ControlPlane.Support;
public sealed record GetSupportGrantsQuery(bool Platform = false, int Page = 1, int PageSize = ListPaging.DefaultPageSize)
    : IRequest<AppResponse<SupportGrantPageResponse>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Support grants are security-sensitive; a revoked or expired grant must not be shown as active.";
}
