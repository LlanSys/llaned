using LE.SharedKernel.Features.Assessment.Questions.Dtos;
using Microsoft.AspNetCore.Components;

namespace LE.UI.Rcl.Features.Assessment.Exams.Components;

public partial class PartView
{
    [Parameter]
    [EditorRequired]
    public PartResponse Part { get; set; } = default!;

    [Parameter]
    public int Depth { get; set; }
}
