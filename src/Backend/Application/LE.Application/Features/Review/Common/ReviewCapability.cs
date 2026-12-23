namespace LE.Application.Features.Review.Common;

public enum ReviewCapability
{
    View = 0,
    Mark = 1,
    Moderate = 2,
    Release = 3,
    Reopen = 4,

    /// <summary>Second or third marking. The batch says who that is.</summary>
    SecondMark = 5,
    PlanSecondMarking = 6
}
