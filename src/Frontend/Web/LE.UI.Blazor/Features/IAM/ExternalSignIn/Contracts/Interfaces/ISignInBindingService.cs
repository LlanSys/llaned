using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.IAM.ExternalSignIn.Dtos;
using LE.SharedKernel.Features.IAM.Users.Dtos;

namespace LE.UI.Blazor.Features.IAM.ExternalSignIn.Contracts.Interfaces;

/// <summary>Microsoft directories and Google domains bound to a workspace for sign-in.</summary>
public interface ISignInBindingService
{
    Task<AppResponse<SignInBindingsResponse>> GetBindingsAsync(CancellationToken cancellationToken = default);

    Task<AppResponse<SsoProviderResponse[]>> GetProvidersAsync(CancellationToken cancellationToken = default);

    Task<AppResponse<SignInBindingLinkResponse>> CreateLinkAsync(string provider, CancellationToken cancellationToken = default);

    Task<AppResponse<bool>> RevokeLinkAsync(Guid requestId, CancellationToken cancellationToken = default);

    Task<AppResponse<bool>> RemoveAsync(Guid bindingId, CancellationToken cancellationToken = default);

    Task<AppResponse<SignInBindingsResponse>> GetWorkspaceBindingsAsync(Guid tenantId, CancellationToken cancellationToken = default);

    Task<AppResponse<bool>> ReleaseAsync(Guid tenantId, Guid bindingId, string reason, CancellationToken cancellationToken = default);
}
