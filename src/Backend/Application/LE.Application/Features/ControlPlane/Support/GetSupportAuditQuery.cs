using MediatR;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane.Support;
using LE.Application.Contracts.Interfaces.Common;
namespace LE.Application.Features.ControlPlane.Support;
public sealed record GetSupportAuditQuery(Guid GrantId, bool Platform = false) : IRequest<AppResponse<IReadOnlyList<SupportAuditResponse>>>, ICachableRequest
{
 public string CacheGroup => "support";
 public string Discriminator => "GetSupportAuditQuery";
 public string? CacheUserId => null;
 public bool IsVersioned => false;
 public bool BypassCache => true;
}
