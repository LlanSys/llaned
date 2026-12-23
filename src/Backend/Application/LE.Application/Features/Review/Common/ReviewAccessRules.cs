using LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;

namespace LE.Application.Features.Review.Common;

/// <summary>
/// Row-level rules: an offering's lecturers and department head see its reviews, Lead and Assistant mark, the Moderator
/// or department head moderates and the Lead releases. review.manage-all covers every offering and is the only way to
/// reopen a batch. The Lead chooses the second and third marker, who may be any lecturer on the course. Whether someone helped mark a batch is decided by the batch itself and nothing here overrides it.
/// </summary>
public static class ReviewAccessRules
{
    public static bool Allows(ReviewActor actor, OfferingAccessResponse? offering, ReviewCapability capability)
    {
        ArgumentNullException.ThrowIfNull(actor);

        var role = offering?.LecturerRole;
        var isHead = offering?.IsHeadOfDepartment == true;

        return capability switch
        {
            ReviewCapability.View => actor.ManageAll || role is not null || isHead,
            ReviewCapability.Mark => actor.CanMark && (actor.ManageAll || role is "Lead" or "Assistant"),
            ReviewCapability.Moderate => actor.CanModerate && (actor.ManageAll || role == "Moderator" || isHead),
            ReviewCapability.Release => actor.CanRelease && (actor.ManageAll || role == "Lead"),
            ReviewCapability.Reopen => actor.ManageAll,
            ReviewCapability.SecondMark => actor.CanMark && (actor.ManageAll || role is not null || isHead),
            ReviewCapability.PlanSecondMarking => actor.CanMark && (actor.ManageAll || role == "Lead"),
            _ => false
        };
    }
}
