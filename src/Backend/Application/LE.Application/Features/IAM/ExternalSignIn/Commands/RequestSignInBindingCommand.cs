using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using MediatR;
using LE.SharedKernel.Features.IAM.ExternalSignIn.Dtos;

namespace LE.Application.Features.IAM.ExternalSignIn.Commands;

/// <summary>
/// Gate 1 of binding: a workspace administrator creates a single-use, expiring binding link for a provider. Binding
/// state is not read through any cached query.
/// </summary>
public sealed record RequestSignInBindingCommand(string Provider)
    : IRequest<AppResponse<SignInBindingLinkResponse>>, INoCacheInvalidation;
