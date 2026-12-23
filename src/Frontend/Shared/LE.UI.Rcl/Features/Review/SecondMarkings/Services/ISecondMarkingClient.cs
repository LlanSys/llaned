using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Review.Batches.Dtos;
using LE.SharedKernel.Features.Review.SecondMarkings.Dtos;

namespace LE.UI.Rcl.Features.Review.SecondMarkings.Services;

/// <summary>Second marking. It is online only, so the offline app has no adapter.</summary>
public interface ISecondMarkingClient
{
    Task<AppResponse<IReadOnlyList<SecondMarkerCandidateResponse>>> GetCandidatesAsync(Guid batchId, CancellationToken ct = default);

    Task<AppResponse<ReviewBatchDetailResponse>> PlanAsync(Guid batchId, PlanSecondMarkingRequest request, CancellationToken ct = default);

    Task<AppResponse<SecondMarkingDetailResponse>> GetAsync(Guid scriptId, CancellationToken ct = default);

    Task<AppResponse<SecondMarkingDetailResponse>> SaveMarkAsync(Guid scriptId, Guid answerId, SaveSecondMarkRequest request, CancellationToken ct = default);

    Task<AppResponse<SecondMarkingDetailResponse>> FinishAsync(Guid scriptId, string rowVersion, CancellationToken ct = default);

    Task<AppResponse<SecondMarkingDetailResponse>> ProposeAsync(Guid scriptId, SettleMarksRequest request, CancellationToken ct = default);

    Task<AppResponse<SecondMarkingDetailResponse>> AcceptAsync(Guid scriptId, string rowVersion, CancellationToken ct = default);

    Task<AppResponse<SecondMarkingDetailResponse>> SendToThirdMarkerAsync(Guid scriptId, string reason, string rowVersion, CancellationToken ct = default);

    Task<AppResponse<SecondMarkingDetailResponse>> DecideAsync(Guid scriptId, SettleMarksRequest request, CancellationToken ct = default);
}
