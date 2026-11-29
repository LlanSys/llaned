using LE.SharedKernel.Features.Assessment.Questions.Dtos;
using Microsoft.AspNetCore.Components;

namespace LE.UI.Rcl.Features.Assessment.Exams.Components;

public partial class QuestionView
{
    [Parameter]
    [EditorRequired]
    public QuestionResponse Question { get; set; } = default!;
}
