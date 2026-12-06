using LE.Application.Contracts.Interfaces.Common;
using MediatR;
using LE.SharedKernel.Dtos.Common;

namespace LE.Application.Features.IAM.Users.Commands;

public sealed record ProcessSsoLoginCommand(
    string Provider, string ProviderKey, Guid? InvitationId = null, string? InvitationToken = null, string? VerifiedEmail = null)
    : IRequest<AppResponse<string>>, INoCacheInvalidation;
