using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.IAM.ExternalSignIn.Queries;

/// <summary>
/// Checks a binding link in the current workspace without consuming it, and returns its provider. Never cached: the
/// link's state changes when it is used or revoked.
/// </summary>
public sealed record InspectSignInBindingRequestQuery(string Ticket) : IRequest<AppResponse<string>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "A binding link must be refused as soon as it is used, revoked or expired.";
}
