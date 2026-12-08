namespace LE.SharedKernel.Features.Review.Batches.Dtos;

/// <summary>A batch review with its scripts, the flags still to settle and the current moderation sample.</summary>
public sealed record ReviewBatchDetailResponse(
    ReviewBatchSummaryResponse Summary,
    string RowVersion,
    string? ReturnComment,
    IReadOnlyList<ReviewScriptSummaryResponse> Scripts,
    IReadOnlyList<ReviewFlagResponse> Flags,
    IReadOnlyList<ModerationSampleResponse> Sample,
    ReviewPermissionsResponse Permissions);
