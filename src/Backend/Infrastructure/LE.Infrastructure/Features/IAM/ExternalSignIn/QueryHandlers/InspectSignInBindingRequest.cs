using MediatR;
using LE.Application.Features.IAM.ExternalSignIn.Queries;
using LE.Domain.Features.IAM.Contracts;
using LE.Infrastructure.Security;
using LE.SharedKernel.Dtos.Common;

namespace LE.Infrastructure.Features.IAM.ExternalSignIn.QueryHandlers;

/// <summary>Validates a binding link in the current workspace without consuming it.</summary>
internal sealed class InspectSignInBindingRequest(IIamUnitOfWork unitOfWork, TimeProvider clock)
    : IRequestHandler<InspectSignInBindingRequestQuery, AppResponse<string>>
{
    public async Task<AppResponse<string>> Handle(InspectSignInBindingRequestQuery request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(request.Ticket) || request.Ticket.Length != 43)
        {
            return AppResponses.Failure<string>("This directory link isn't valid.");
        }

        var hash = SingleUseCredential.Hash(request.Ticket);
        var bindingRequest = await unitOfWork.SignInBindingRequestRepository
            .FirstOrDefaultAsync(item => item.TicketHash == hash, cancellationToken)
            .ConfigureAwait(false);

        return bindingRequest is not null && bindingRequest.IsUsable(clock.GetUtcNow())
            ? AppResponses.Success(bindingRequest.Provider)
            : AppResponses.Failure<string>("This directory link has expired, was already used or isn't valid.");
    }
}
