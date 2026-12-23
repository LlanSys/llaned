using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane.Staff;

namespace LE.Application.Features.ControlPlane.Staff;

public interface IPlatformStaffService
{
    Task<AppResponse<PlatformStaffPageResponse>> ListAsync(
        string? search,
        int page,
        int pageSize,
        CancellationToken cancellationToken
    );
    Task<AppResponse<PlatformStaffAuditPageResponse>> HistoryAsync(
        string userId,
        int page,
        int pageSize,
        CancellationToken cancellationToken
    );
    Task<AppResponse<PlatformStaffResponse>> CreateAsync(
        CreatePlatformStaffRequest request,
        CancellationToken cancellationToken
    );
    Task<AppResponse<PlatformStaffResponse>> UpdateAsync(
        string userId,
        UpdatePlatformStaffRequest request,
        CancellationToken cancellationToken
    );
    Task<AppResponse<bool>> InviteAsync(
        string userId,
        PlatformStaffInvitationRequest request,
        CancellationToken cancellationToken
    );
}
