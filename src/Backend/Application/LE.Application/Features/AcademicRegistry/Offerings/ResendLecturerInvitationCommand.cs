using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;
using MediatR;

namespace LE.Application.Features.AcademicRegistry.Offerings;

/// <summary>Sends a new invitation email to a lecturer on the offering who hasn't accepted yet.</summary>
public sealed record ResendLecturerInvitationCommand(Guid OfferingId, string UserId)
    : IRequest<AppResponse<OfferingDetailResponse>>, INoCacheInvalidation;
