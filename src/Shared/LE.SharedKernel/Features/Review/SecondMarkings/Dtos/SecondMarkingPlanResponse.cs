namespace LE.SharedKernel.Features.Review.SecondMarkings.Dtos;

/// <summary>
/// How a batch is second marked and where each script stands. Scope is Off, Sample or All. MarksHidden means the signed-in
/// user is the second marker, so the first marks and suggestions are left out of what they receive.
/// </summary>
public sealed record SecondMarkingPlanResponse(
    string Scope,
    decimal TolerancePercent,
    string? SecondMarkerId,
    string? ThirdMarkerId,
    bool CanPlan,
    bool MarksHidden,
    IReadOnlyList<SecondMarkingSummaryResponse> Scripts);
