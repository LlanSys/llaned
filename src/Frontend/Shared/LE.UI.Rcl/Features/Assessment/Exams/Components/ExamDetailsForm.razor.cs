using LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;
using LE.SharedKernel.Features.Assessment.Exams.Dtos;
using LE.UI.Rcl.Features.AcademicRegistry.Common.Services;
using Microsoft.AspNetCore.Components;

namespace LE.UI.Rcl.Features.Assessment.Exams.Components;

public partial class ExamDetailsForm
{
    private DateTime? _date;

    [Parameter]
    [EditorRequired]
    public ExamRequest Model { get; set; } = default!;

    [Parameter]
    public IReadOnlyList<OfferingResponse> Offerings { get; set; } = [];

    [Parameter]
    public bool ShowOffering { get; set; }

    [Inject]
    private IAcademicPresentation Presentation { get; set; } = default!;

    protected override void OnParametersSet()
    {
        _date = Model.ScheduledOn?.ToDateTime(TimeOnly.MinValue);
    }

    private void OnDateChanged(DateTime? value)
    {
        _date = value;
        Model.ScheduledOn = value is { } date ? DateOnly.FromDateTime(date) : null;
    }

    private static string Label(OfferingResponse offering)
    {
        return $"{offering.CourseCode} · {offering.TermName} · Group {offering.GroupCode}";
    }

    private string OfferingLabel(Guid id)
    {
        var offering = Offerings.FirstOrDefault(item => item.Id == id);
        return id == Guid.Empty || offering is null ? string.Empty : Label(offering);
    }
}
