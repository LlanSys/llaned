using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;
using LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;
using LE.UI.Blazor.Features.AcademicRegistry.Common;
using LE.UI.Blazor.Features.Shared.BackendApi.Contracts.Interfaces;
using LE.UI.Rcl.Features.AcademicRegistry.Offerings.Services;

namespace LE.UI.Blazor.Features.AcademicRegistry.Offerings.Implementations;

internal sealed class CourseOfferingsClient(IBackendApiClient api, AcademicRegistryEndpoints endpoints) : ICourseOfferingsClient
{
    public Task<AppResponse<AcademicPage<OfferingResponse>>> GetOfferingsAsync(AcademicListQuery query, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        return api.SendAsync<AcademicPage<OfferingResponse>>(HttpMethod.Get, endpoints.Path("offerings") + query.ToQueryString(),
            cancellationToken: ct);
    }

    public Task<AppResponse<OfferingDetailResponse>> GetOfferingAsync(Guid id, CancellationToken ct = default)
    {
        return api.SendAsync<OfferingDetailResponse>(HttpMethod.Get, endpoints.Path($"offerings/{id:D}"), cancellationToken: ct);
    }

    public Task<AppResponse<OfferingDetailResponse>> CreateOfferingAsync(CreateOfferingRequest request, CancellationToken ct = default)
    {
        return api.SendAsync<OfferingDetailResponse>(HttpMethod.Post, endpoints.Path("offerings"), request, cancellationToken: ct);
    }

    public Task<AppResponse<OfferingDetailResponse>> AssignLecturerAsync(Guid id, AssignLecturerRequest request, CancellationToken ct = default)
    {
        return api.SendAsync<OfferingDetailResponse>(HttpMethod.Post, endpoints.Path($"offerings/{id:D}/lecturers"), request,
            cancellationToken: ct);
    }

    public Task<AppResponse<OfferingDetailResponse>> InviteLecturerAsync(Guid id, InviteLecturerRequest request, CancellationToken ct = default)
    {
        return api.SendAsync<OfferingDetailResponse>(HttpMethod.Post, endpoints.Path($"offerings/{id:D}/lecturers/invite"), request,
            cancellationToken: ct);
    }

    public Task<AppResponse<OfferingDetailResponse>> ResendInvitationAsync(Guid id, string userId, CancellationToken ct = default)
    {
        return api.SendAsync<OfferingDetailResponse>(HttpMethod.Post,
            endpoints.Path($"offerings/{id:D}/lecturers/{Uri.EscapeDataString(userId)}/invitation"), cancellationToken: ct);
    }

    public Task<AppResponse<OfferingDetailResponse>> UnassignLecturerAsync(Guid id, string userId, CancellationToken ct = default)
    {
        return api.SendAsync<OfferingDetailResponse>(HttpMethod.Delete,
            endpoints.Path($"offerings/{id:D}/lecturers/{Uri.EscapeDataString(userId)}"), cancellationToken: ct);
    }

    public Task<AppResponse<OfferingDetailResponse>> ChangeStatusAsync(Guid id, bool activate, CancellationToken ct = default)
    {
        return api.SendAsync<OfferingDetailResponse>(HttpMethod.Post,
            endpoints.Path($"offerings/{id:D}/{(activate ? "activate" : "close")}"), cancellationToken: ct);
    }
}
