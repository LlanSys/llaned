using LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;

namespace LE.Application.Features.Intake.Common;

/// <summary>
/// Row-level rule: intake on an offering belongs to its Lead or Assistant lecturers. intake.manage-all (an exams clerk
/// or officer) covers every offering in the workspace. Users without either never see the offering's batches.
/// </summary>
public static class IntakeAccessRules
{
    public static bool Allows(IntakeActor actor, OfferingAccessResponse? offering)
    {
        ArgumentNullException.ThrowIfNull(actor);

        if (actor.ManageAll)
        {
            return true;
        }

        return offering?.LecturerRole is "Lead" or "Assistant";
    }
}
