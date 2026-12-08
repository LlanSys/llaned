using LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;

namespace LE.Application.Features.Reporting.Common;

/// <summary>
/// Row-level rules: an offering's lecturers and department head see its marksheet, and the Lead issues it and chooses
/// which exams count. reporting.manage-all covers every offering.
/// </summary>
public static class ReportingAccessRules
{
    public static bool CanView(ReportingActor actor, OfferingAccessResponse? offering)
    {
        ArgumentNullException.ThrowIfNull(actor);
        return offering is not null && (actor.ManageAll || offering.LecturerRole is not null || offering.IsHeadOfDepartment);
    }

    public static bool CanIssue(ReportingActor actor, OfferingAccessResponse? offering)
    {
        ArgumentNullException.ThrowIfNull(actor);
        return offering is not null && actor.CanIssue && (actor.ManageAll || offering.LecturerRole == "Lead");
    }
}
