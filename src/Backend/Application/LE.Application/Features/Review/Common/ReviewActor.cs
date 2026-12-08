namespace LE.Application.Features.Review.Common;

/// <summary>The signed-in user for row-level checks: their identifier and the review permissions they hold.</summary>
public sealed record ReviewActor(string UserId, bool ManageAll, bool CanMark, bool CanModerate, bool CanRelease);
