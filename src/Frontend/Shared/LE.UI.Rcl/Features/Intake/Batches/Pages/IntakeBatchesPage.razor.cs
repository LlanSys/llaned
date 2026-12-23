using LE.SharedKernel.Features.Intake.Batches.Dtos;
using LE.SharedKernel.Validation.Features.Intake.Validators;
using LE.UI.Rcl.Features.AcademicRegistry.Common.Services;
using LE.UI.Rcl.Features.Intake.Batches.Services;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace LE.UI.Rcl.Features.Intake.Batches.Pages;

public partial class IntakeBatchesPage
{
    private readonly CreateBatchRequestValidator _validator = new();
    private IReadOnlyList<BatchSummaryResponse> _items = [];
    private IntakeExamOptionResponse? _exam;
    private bool _hasExams;
    private CreateBatchRequest _create = new();
    private string? _status;
    private DateTime? _opensOn;
    private TimeSpan? _opensAt;
    private DateTime? _dueOn;
    private TimeSpan? _dueAt;
    private bool _creating;
    private int _page = 1;
    private int _total;
    private bool _loading;
    private bool _saving;

    [Inject]
    private IIntakeClient Client { get; set; } = default!;

    [Inject]
    private IAcademicAccess Access { get; set; } = default!;

    [Inject]
    private IAcademicPresentation Presentation { get; set; } = default!;

    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    [Inject]
    private TimeProvider Clock { get; set; } = default!;

    [Inject]
    private ISnackbar Snackbar { get; set; } = default!;

    private DateTime? SittingDate => _create.SittingDate?.ToDateTime(TimeOnly.MinValue);

    private bool IsWindow => string.Equals(_create.Source, "StudentSubmission", StringComparison.Ordinal);

    protected override Task OnInitializedAsync()
    {
        return LoadAsync();
    }

    private async Task LoadAsync()
    {
        _loading = true;
        var response = await Client.GetBatchesAsync(_status, _page, Presentation.PageSize);
        _loading = false;

        if (response.IsSuccess && response.Data is not null)
        {
            _items = response.Data.Items;
            _total = response.Data.TotalRecords;
            _page = response.Data.Page;
        }
        else
        {
            Snackbar.Add(response.Message ?? "Could not load batches.", Severity.Warning);
        }
    }

    private Task FilterAsync(string? status)
    {
        _status = status;
        _page = 1;
        return LoadAsync();
    }

    private Task PageAsync(int page)
    {
        _page = page;
        return LoadAsync();
    }

    private async Task BeginCreateAsync()
    {
        var exams = await Client.GetExamsAsync(null, 1, Presentation.PageSize);
        var options = exams.Data?.Items ?? [];
        _hasExams = options.Count > 0 || !exams.IsSuccess;
        _exam = options.Count == 1 ? options[0] : null;

        if (!exams.IsSuccess)
        {
            Snackbar.Add(exams.Message ?? "Published exams could not be listed.", Severity.Warning);
        }

        _create = new CreateBatchRequest
        {
            ExamId = _exam?.ExamId ?? Guid.Empty,
            SittingDate = _exam?.ScheduledOn
        };

        // A new window opens now (workspace time) and is due in a week at the same time, until changed.
        var now = Presentation.ToWorkspaceTime(Clock.GetUtcNow());
        _opensOn = now.Date;
        _opensAt = new TimeSpan(now.Hour, now.Minute, 0);
        _dueOn = now.Date.AddDays(7);
        _dueAt = _opensAt;
        _creating = true;
    }

    private static string ExamLabel(IntakeExamOptionResponse exam)
    {
        return $"{exam.CourseCode} · {exam.Title} · {exam.TermName} · Group {exam.GroupCode}";
    }

    private void SelectExam(IntakeExamOptionResponse? exam)
    {
        _exam = exam;
        _create.ExamId = exam?.ExamId ?? Guid.Empty;
    }

    private void OnSittingDateChanged(DateTime? value)
    {
        _create.SittingDate = value is { } date ? DateOnly.FromDateTime(date) : null;
    }

    private async Task CreateAsync()
    {
        if (IsWindow)
        {
            _create.OpensAt = _opensOn is { } opens ? Presentation.FromWorkspaceTime(opens.Date + (_opensAt ?? TimeSpan.Zero)) : null;
            _create.DueAt = _dueOn is { } due ? Presentation.FromWorkspaceTime(due.Date + (_dueAt ?? TimeSpan.Zero)) : null;
            _create.SittingDate = null;
        }

        var validation = await _validator.ValidateAsync(_create);

        if (!validation.IsValid)
        {
            Snackbar.Add(validation.Errors[0].ErrorMessage, Severity.Warning);
            return;
        }

        _saving = true;
        var response = await Client.CreateBatchAsync(_create);
        _saving = false;
        Snackbar.Add(response.Message ?? (response.IsSuccess ? "Batch opened." : "Could not open the batch."),
            response.IsSuccess ? Severity.Success : Severity.Error);

        if (response.IsSuccess && response.Data is not null)
        {
            Navigation.NavigateTo($"/intake/batches/{response.Data.Summary.Id}");
        }
    }
}
