using LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;

namespace LE.Application.Features.Assessment.Common;

/// <summary>
/// Row-level rules: authors are the offering's Lead or Assistant lecturers, moderators are its Moderator or the
/// department head, publishers are its Lead. exams.manage-all (exams officer) overrides all of them.
/// </summary>
public static class ExamAccessRules
{
    public static bool Allows(AssessmentActor actor, OfferingAccessResponse? offering, ExamCapability capability)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (actor.ManageAll)
        {
            return true;
        }

        if (offering is null)
        {
            return false;
        }

        var role = offering.LecturerRole;
        var author = role is "Lead" or "Assistant";
        var moderator = role == "Moderator" || offering.IsHeadOfDepartment;
        var lead = role == "Lead";

        return capability switch
        {
            ExamCapability.View => role is not null || offering.IsHeadOfDepartment,
            ExamCapability.Author => author,
            ExamCapability.Moderate => moderator,
            ExamCapability.Publish => lead,
            ExamCapability.Booklets => author,
            _ => false
        };
    }
}
