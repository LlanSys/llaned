using System.Security.Claims;
using LE.Domain.Features.ControlPlane.Support.Entities;
namespace LE.Application.Features.ControlPlane.Support;
public interface ISupportSessionGuard
{
 Task<SupportGrant?> ValidateAsync(ClaimsPrincipal principal,CancellationToken ct);
}
