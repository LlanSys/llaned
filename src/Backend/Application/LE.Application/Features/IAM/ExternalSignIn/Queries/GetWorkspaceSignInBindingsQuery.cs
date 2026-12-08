using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.IAM.ExternalSignIn.Dtos;
using MediatR;

namespace LE.Application.Features.IAM.ExternalSignIn.Queries;

/// <summary>Platform staff view of another workspace's bindings and pending links. Never cached.</summary>
public sealed record GetWorkspaceSignInBindingsQuery(Guid TenantId) : IRequest<AppResponse<SignInBindingsResponse>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "Platform staff must see the current connected directories before releasing one.";
}
