using LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;

namespace LE.Application.Features.Grading.Common;

/// <summary>
/// Row-level rule: grading on an offering belongs to its Lead or Assistant lecturers. grading.manage-all (an exams
/// clerk or officer) covers every offering in the workspace. Users without either never see the offering's runs.
/// </summary>
public static class GradingAccessRules
{
    public static bool Allows(GradingActor actor, OfferingAccessResponse? offering)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (actor.ManageAll)
        {
            return true;
        }

        return offering?.LecturerRole is "Lead" or "Assistant";
    }
}
