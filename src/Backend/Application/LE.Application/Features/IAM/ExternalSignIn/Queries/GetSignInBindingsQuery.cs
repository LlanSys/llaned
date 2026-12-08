using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.IAM.ExternalSignIn.Dtos;
using MediatR;

namespace LE.Application.Features.IAM.ExternalSignIn.Queries;

/// <summary>Bindings and pending binding links of the current workspace. Never cached: it is security state.</summary>
public sealed record GetSignInBindingsQuery : IRequest<AppResponse<SignInBindingsResponse>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Connected directories decide who can sign in, so administrators must see their current state.";
}
