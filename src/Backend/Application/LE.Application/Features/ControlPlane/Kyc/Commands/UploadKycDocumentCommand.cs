using LE.Application.Contracts.Interfaces.Common;
using MediatR;
using LE.SharedKernel.Dtos.Common;

namespace LE.Application.Features.ControlPlane.Kyc.Commands;

public sealed record UploadKycDocumentCommand(
    Guid TenantId, string? Token, string DocumentType, string FileName, long Length, Stream Content, string? OtherDocumentName = null)
    : IRequest<AppResponse<Guid>>, INoCacheInvalidation
{
    public override string ToString()
    {
        return nameof(UploadKycDocumentCommand);
    }
}
