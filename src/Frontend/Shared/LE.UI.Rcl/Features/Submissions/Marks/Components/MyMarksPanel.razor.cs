using LE.SharedKernel.Features.Submissions.Marks.Dtos;
using LE.UI.Rcl.Features.AcademicRegistry.Common.Services;
using LE.UI.Rcl.Features.Submissions.Windows.Services;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace LE.UI.Rcl.Features.Submissions.Marks.Components;

/// <summary>The student's released marks.</summary>
public partial class MyMarksPanel
{
    private IReadOnlyList<StudentMarkResponse> _marks = [];
    private bool _loading;

    [Inject]
    private IStudentSubmissionsClient Client { get; set; } = default!;

    [Inject]
    private IAcademicPresentation Presentation { get; set; } = default!;

    [Inject]
    private ISnackbar Snackbar { get; set; } = default!;

    protected override Task OnInitializedAsync()
    {
        return LoadAsync();
    }

    public async Task LoadAsync()
    {
        _loading = true;
        var response = await Client.GetMarksAsync();
        _loading = false;

        if (response.IsSuccess)
        {
            _marks = response.Data ?? [];
        }
        else
        {
            Snackbar.Add(response.Message ?? "Your marks could not be loaded.", Severity.Warning);
        }

        StateHasChanged();
    }
}
