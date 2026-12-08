namespace LE.SharedKernel.Features.Review;

/// <summary>Module, page and permission names for reviewing, moderating and releasing marks.</summary>
public static class ReviewAccess
{
    public const string ModuleKey = "review";
    public const string ReviewPage = "/review";

    public const string View = "review.view";
    public const string Mark = "review.mark";
    public const string Moderate = "review.moderate";
    public const string Release = "review.release";
    public const string ManageAll = "review.manage-all";
}
