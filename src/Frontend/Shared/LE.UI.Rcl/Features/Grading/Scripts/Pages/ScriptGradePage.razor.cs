using LE.SharedKernel.Features.Grading.Scripts.Dtos;
using LE.UI.Rcl.Features.AcademicRegistry.Common.Services;
using LE.UI.Rcl.Features.Grading.Runs.Services;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace LE.UI.Rcl.Features.Grading.Scripts.Pages;

/// <summary>A script grade: the page images beside each answer's marks, criterion scores and reasons, reading and flags.</summary>
public partial class ScriptGradePage
{
    private ScriptGradeDetailResponse? _grade;
    private IReadOnlyList<ScriptGradeSummaryResponse> _history = [];
    private string? _image;
    private int _page;
    private bool _busy;

    [Parameter]
    public Guid ScriptGradeId
    {
        get; set;
    }

    [Inject]
    private IGradingClient Client { get; set; } = default!;

    [Inject]
    private IAcademicPresentation Presentation { get; set; } = default!;

    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    [Inject]
    private ISnackbar Snackbar { get; set; } = default!;

    protected override async Task OnParametersSetAsync()
    {
        _page = 0;
        _image = null;
        var response = await Client.GetScriptGradeAsync(ScriptGradeId);

        if (!response.IsSuccess || response.Data is null)
        {
            Snackbar.Add(response.Message ?? "Could not load the script grade.", Severity.Warning);
            return;
        }

        _grade = response.Data;
        var history = await Client.GetHistoryAsync(_grade.Grade.ScriptId);
        _history = history.Data ?? [];

        if (_grade.Grade.PageCount > 0)
        {
            await ShowPageAsync(1);
        }
    }

    private async Task ShowPageAsync(int page)
    {
        _page = page;
        var response = await Client.GetPageImageAsync(ScriptGradeId, page);
        _image = response.IsSuccess && response.Data is not null
            ? $"data:{response.Data.ContentType};base64,{Convert.ToBase64String(response.Data.Content)}"
            : null;
    }

    private async Task RegradeAsync()
    {
        _busy = true;
        var response = await Client.RegradeAsync(ScriptGradeId);
        _busy = false;
        Snackbar.Add(response.Message ?? (response.IsSuccess ? "Script queued for grading." : "Could not grade the script again."),
            response.IsSuccess ? Severity.Success : Severity.Error);

        if (response.IsSuccess && response.Data is not null)
        {
            Navigation.NavigateTo($"/grading/runs/{response.Data.RunId}");
        }
    }
}
