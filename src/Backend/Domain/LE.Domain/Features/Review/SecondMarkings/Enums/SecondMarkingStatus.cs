namespace LE.Domain.Features.Review.SecondMarkings.Enums;

public enum SecondMarkingStatus
{
    /// <summary>The second marker is still marking; nobody else sees their marks.</summary>
    Open = 0,

    /// <summary>The two totals are too far apart, so the markers must agree marks.</summary>
    Differs = 1,

    WithThirdMarker = 2,
    Settled = 3
}
