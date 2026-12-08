using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.IAM.Users.Commands;

/// <summary>
/// Removes one of the signed-in user's own passkeys. The passkey list bypasses the cache, so nothing cached changes.
/// </summary>
public sealed record RemovePasskeyCommand(Guid PasskeyId) : IRequest<AppResponse<bool>>, INoCacheInvalidation;
