namespace LE.SharedKernel.Features.Review.Batches.Dtos;

/// <summary>How many scripts were approved together, the ones left out and why, and the batch afterwards.</summary>
public sealed record BulkApproveResponse(int Approved, IReadOnlyList<BulkSkipResponse> Skipped, ReviewBatchDetailResponse Batch);
