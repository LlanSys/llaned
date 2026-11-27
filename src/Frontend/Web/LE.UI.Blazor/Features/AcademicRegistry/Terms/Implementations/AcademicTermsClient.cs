using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;
using LE.SharedKernel.Features.AcademicRegistry.Terms.Dtos;
using LE.UI.Blazor.Features.AcademicRegistry.Common;
using LE.UI.Blazor.Features.Shared.BackendApi.Contracts.Interfaces;
using LE.UI.Rcl.Features.AcademicRegistry.Terms.Services;

namespace LE.UI.Blazor.Features.AcademicRegistry.Terms.Implementations;

internal sealed class AcademicTermsClient(IBackendApiClient api, AcademicRegistryEndpoints endpoints) : IAcademicTermsClient
{
    public Task<AppResponse<AcademicPage<TermResponse>>> GetTermsAsync(AcademicListQuery query, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(query);
        return api.SendAsync<AcademicPage<TermResponse>>(HttpMethod.Get, endpoints.Path("terms") + query.ToQueryString(), cancellationToken: ct);
    }

    public Task<AppResponse<TermResponse>> SaveTermAsync(Guid? id, TermRequest request, CancellationToken ct = default)
    {
        return id is { } existing
            ? api.SendAsync<TermResponse>(HttpMethod.Put, endpoints.Path($"terms/{existing:D}"), request, cancellationToken: ct)
            : api.SendAsync<TermResponse>(HttpMethod.Post, endpoints.Path("terms"), request, cancellationToken: ct);
    }

    public Task<AppResponse<TermResponse>> ActivateTermAsync(Guid id, CancellationToken ct = default)
    {
        return api.SendAsync<TermResponse>(HttpMethod.Post, endpoints.Path($"terms/{id:D}/activate"), cancellationToken: ct);
    }

    public Task<AppResponse<TermResponse>> CloseTermAsync(Guid id, CancellationToken ct = default)
    {
        return api.SendAsync<TermResponse>(HttpMethod.Post, endpoints.Path($"terms/{id:D}/close"), cancellationToken: ct);
    }
}
