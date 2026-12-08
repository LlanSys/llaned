using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.IAM.ExternalSignIn.Commands;

/// <summary>Removes a directory or domain binding from the current workspace (soft delete).</summary>
public sealed record RemoveSignInBindingCommand(Guid BindingId) : IRequest<AppResponse<bool>>, INoCacheInvalidation;
