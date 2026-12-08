using LE.SharedKernel.Features.Reporting.Marksheets.Dtos;
using LE.UI.Rcl.Features.AcademicRegistry.Common.Services;
using LE.UI.Rcl.Features.Reporting.Common;
using LE.UI.Rcl.Features.Reporting.Common.Services;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace LE.UI.Rcl.Features.Reporting.Marksheets.Pages;

/// <summary>The courses the user may see marksheets for.</summary>
public partial class MarksheetsPage
{
    private IReadOnlyList<MarksheetSummaryResponse> _items = [];
    private IReadOnlyList<MarksheetSummaryResponse> _filtered = [];
    private string? _search;
    private Guid? _termId;
    private int _page = 1;
    private bool _loading;

    [Inject]
    private IReportingClient Client { get; set; } = default!;

    [Inject]
    private IAcademicPresentation Presentation { get; set; } = default!;

    [Inject]
    private ISnackbar Snackbar { get; set; } = default!;

    private IEnumerable<MarksheetSummaryResponse> PageItems => _filtered.Skip((_page - 1) * ReportingUi.PageSize).Take(ReportingUi.PageSize);

    protected override Task OnInitializedAsync()
    {
        return LoadAsync();
    }

    private async Task LoadAsync()
    {
        _loading = true;
        var response = await Client.GetMarksheetsAsync();
        _loading = false;

        if (response.IsSuccess)
        {
            _items = response.Data ?? [];
            Filter();
        }
        else
        {
            Snackbar.Add(ReportingUi.Message(response, "Could not load the marksheets."), Severity.Warning);
        }
    }

    private void Search(string? value)
    {
        _search = value;
        Filter();
    }

    private void FilterTerm(Guid? termId)
    {
        _termId = termId;
        Filter();
    }

    private void Filter()
    {
        _page = 1;
        var text = _search?.Trim() ?? string.Empty;
        _filtered = _items
            .Where(item => _termId is null || item.TermId == _termId)
            .Where(item => item.CourseCode.Contains(text, StringComparison.OrdinalIgnoreCase) || item.CourseTitle.Contains(text, StringComparison.OrdinalIgnoreCase))
            .ToList();
    }
}
