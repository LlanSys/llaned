using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;
using LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;

namespace LE.UI.Rcl.Features.AcademicRegistry.Offerings.Services;

public interface ICourseOfferingsClient
{
    Task<AppResponse<AcademicPage<OfferingResponse>>> GetOfferingsAsync(AcademicListQuery query, CancellationToken ct = default);

    Task<AppResponse<OfferingDetailResponse>> GetOfferingAsync(Guid id, CancellationToken ct = default);

    Task<AppResponse<OfferingDetailResponse>> CreateOfferingAsync(CreateOfferingRequest request, CancellationToken ct = default);

    Task<AppResponse<OfferingDetailResponse>> AssignLecturerAsync(Guid id, AssignLecturerRequest request, CancellationToken ct = default);

    Task<AppResponse<OfferingDetailResponse>> InviteLecturerAsync(Guid id, InviteLecturerRequest request, CancellationToken ct = default);

    Task<AppResponse<OfferingDetailResponse>> ResendInvitationAsync(Guid id, string userId, CancellationToken ct = default);

    Task<AppResponse<OfferingDetailResponse>> UnassignLecturerAsync(Guid id, string userId, CancellationToken ct = default);

    Task<AppResponse<OfferingDetailResponse>> ChangeStatusAsync(Guid id, bool activate, CancellationToken ct = default);
}
