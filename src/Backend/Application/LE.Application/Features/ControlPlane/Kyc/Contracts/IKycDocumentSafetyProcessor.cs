namespace LE.Application.Features.ControlPlane.Kyc.Contracts;

public interface IKycDocumentSafetyProcessor
{
    Task<int> ProcessBatchAsync(CancellationToken cancellationToken);
}
