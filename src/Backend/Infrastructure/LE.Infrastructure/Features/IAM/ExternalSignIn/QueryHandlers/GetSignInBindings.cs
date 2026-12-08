using MediatR;
using LE.Application.Features.IAM.ExternalSignIn.Queries;
using LE.Domain.Features.IAM.Contracts;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.IAM.ExternalSignIn.Dtos;

namespace LE.Infrastructure.Features.IAM.ExternalSignIn.QueryHandlers;

internal sealed class GetSignInBindings(IIamUnitOfWork unitOfWork, TimeProvider clock)
    : IRequestHandler<GetSignInBindingsQuery, AppResponse<SignInBindingsResponse>>
{
    public async Task<AppResponse<SignInBindingsResponse>> Handle(GetSignInBindingsQuery request, CancellationToken cancellationToken)
    {
        return AppResponses.Success(await SignInBindingListing.ReadAsync(unitOfWork, clock.GetUtcNow(), cancellationToken)
            .ConfigureAwait(false));
    }
}
