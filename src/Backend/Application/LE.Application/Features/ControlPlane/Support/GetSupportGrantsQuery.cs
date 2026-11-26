using MediatR;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane.Support;
using LE.Application.Contracts.Interfaces.Common;
namespace LE.Application.Features.ControlPlane.Support;
public sealed record GetSupportGrantsQuery(bool Platform = false) : IRequest<AppResponse<IReadOnlyList<SupportGrantResponse>>>, ICachableRequest
{
 public string CacheGroup => "support";
 public string Discriminator => "GetSupportGrantsQuery";
 public string? CacheUserId => null;
 public bool IsVersioned => false;
 public bool BypassCache => true;
}
