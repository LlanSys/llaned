using LE.SharedKernel.Features.Grading.Scripts.Dtos;
using Microsoft.AspNetCore.Components;

namespace LE.UI.Rcl.Features.Grading.Runs.Components;

/// <summary>Script grades with student, marks, review flags and status.</summary>
public partial class ScriptGradeTable
{
    [Parameter]
    public IReadOnlyList<ScriptGradeSummaryResponse> Items { get; set; } = [];
}
