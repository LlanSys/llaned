using LE.SharedKernel.Features.Submissions.Windows.Dtos;
using LE.UI.Rcl.Features.AcademicRegistry.Common.Services;
using LE.UI.Rcl.Features.Submissions.Marks.Components;
using LE.UI.Rcl.Features.Submissions.Windows.Services;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace LE.UI.Rcl.Features.Submissions.Windows.Pages;

/// <summary>The student's exams that take uploads: open, upcoming and recently closed windows with where their script stands.</summary>
public partial class StudentWindowsPage
{
    private IReadOnlyList<StudentWindowResponse> _windows = [];
    private MyMarksPanel? _marks;
    private int _page = 1;
    private int _total;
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

    private async Task RefreshAsync()
    {
        await LoadAsync();

        if (_marks is not null)
        {
            await _marks.LoadAsync();
        }
    }

    private Task PageAsync(int page)
    {
        _page = page;
        return LoadAsync();
    }

    private async Task LoadAsync()
    {
        _loading = true;
        var response = await Client.GetWindowsAsync(_page, Presentation.PageSize);
        _loading = false;

        if (response.IsSuccess && response.Data is not null)
        {
            _windows = response.Data.Items;
            _total = response.Data.TotalRecords;
            _page = response.Data.Page;
        }
        else
        {
            Snackbar.Add(response.Message ?? "Your exams could not be loaded.", Severity.Warning);
        }
    }
}
