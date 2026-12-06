using LE.Application.Contracts.Interfaces.Common;
using MediatR;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane.Kyc.Dtos;

namespace LE.Application.Features.ControlPlane.Kyc.Commands;

public sealed record ReviewKycDocumentCommand(Guid TenantId, Guid DocumentId, ReviewKycDocumentRequest Request)
    : IRequest<AppResponse<bool>>, INoCacheInvalidation;
