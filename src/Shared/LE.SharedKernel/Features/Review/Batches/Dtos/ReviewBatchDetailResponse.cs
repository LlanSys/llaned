using LE.SharedKernel.Features.Review.SecondMarkings.Dtos;

namespace LE.SharedKernel.Features.Review.Batches.Dtos;

/// <summary>
/// A batch review with its scripts, the flags still to settle and the current moderation sample. OfflineCopies counts the
/// copies of this batch on devices now, MyOfflineCopies those of the signed-in user; their unsynced changes are refused
/// once the batch is submitted.
/// </summary>
public sealed record ReviewBatchDetailResponse(
    ReviewBatchSummaryResponse Summary,
    string RowVersion,
    string? ReturnComment,
    IReadOnlyList<ReviewScriptSummaryResponse> Scripts,
    IReadOnlyList<ReviewFlagResponse> Flags,
    IReadOnlyList<ModerationSampleResponse> Sample,
    ReviewPermissionsResponse Permissions)
{
    /// <summary>Null only in a copy an older offline app saved.</summary>
    public SecondMarkingPlanResponse? SecondMarking
    {
        get; init;
    }

    public int OfflineCopies
    {
        get; init;
    }

    public int MyOfflineCopies
    {
        get; init;
    }
}
