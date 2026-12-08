namespace LE.SharedKernel.Features.Review.Batches.Dtos;

/// <summary>What the user may do here. HelpedMark explains why someone who otherwise moderates may not: they marked this batch.</summary>
public sealed record ReviewPermissionsResponse(bool CanMark, bool CanModerate, bool CanRelease, bool CanReopen, bool HelpedMark);
