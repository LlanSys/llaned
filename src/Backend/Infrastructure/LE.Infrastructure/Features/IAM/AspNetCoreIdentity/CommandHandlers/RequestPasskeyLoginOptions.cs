using LE.Domain.Shared.Contracts.Common;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.IAM.Users.Commands;
using LE.Application.Features.IAM.Users.Contracts.Interfaces;
using LE.Domain.Features.IAM.Contracts;
using LE.Domain.Features.IAM.Users.Entities;
using LE.SharedKernel.Dtos.Common;
using MediatR;

using Microsoft.Extensions.Caching.Distributed;
using LE.SharedKernel.Features.IAM.Users.Dtos;

namespace LE.Infrastructure.Features.IAM.AspNetCoreIdentity.CommandHandlers;

/// <summary>
/// Issues passkey sign-in options. They never depend on an account: the browser offers the passkeys it holds for this
/// domain (an empty <c>allowCredentials</c>), so an anonymous caller cannot learn which user names or emails exist.
/// The account is checked only when the passkey comes back, in <see cref="LoginWithPasskey"/>.
/// </summary>
internal sealed class RequestPasskeyLoginOptions(
    IPasskeyService passkeyService,
    IIamUnitOfWork unitOfWork, ICurrentTenantProvider tenantProvider,
    TimeProvider timeProvider) : IRequestHandler<RequestPasskeyLoginOptionsCommand, AppResponse<PasskeyLoginOptionsResponse>>
{
    public async Task<AppResponse<PasskeyLoginOptionsResponse>> Handle(RequestPasskeyLoginOptionsCommand request, CancellationToken cancellationToken)
    {
        var options = await passkeyService.RequestAssertionAsync(cancellationToken).ConfigureAwait(false);
        var correlationId = Guid.CreateVersion7();
        await unitOfWork.PasskeyChallengeRepository.ReplaceAsync(new PasskeyChallenge
        {
            Key = PasskeyChallengeKeys.Assertion(correlationId),
            TenantId = tenantProvider.TenantId,
            OptionsJson = JsonSerializer.Serialize(options),
            ExpiresAtUtc = timeProvider.GetUtcNow().UtcDateTime.AddMinutes(5),
            CreatedBy = ICurrentActorProvider.SystemActor
        }, cancellationToken).ConfigureAwait(false);

        await unitOfWork.CompleteAsync(cancellationToken).ConfigureAwait(false);

        var response = new PasskeyLoginOptionsResponse(options, correlationId);
        return AppResponses.Success("Login options generated.", response);
    }
}
