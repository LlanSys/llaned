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
    private IReadOnlyList<IntakeExamOptionResponse> _exams = [];
    private CreateBatchRequest _create = new();
    private string? _status;
    private bool _creating;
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
    private ISnackbar Snackbar { get; set; } = default!;

    private DateTime? SittingDate => _create.SittingDate?.ToDateTime(TimeOnly.MinValue);

    protected override Task OnInitializedAsync()
    {
        return LoadAsync();
    }

    private async Task LoadAsync()
    {
        _loading = true;
        var response = await Client.GetBatchesAsync(_status);
        _loading = false;

        if (response.IsSuccess)
        {
            _items = response.Data ?? [];
        }
        else
        {
            Snackbar.Add(response.Message ?? "Could not load batches.", Severity.Warning);
        }
    }

    private Task FilterAsync(string? status)
    {
        _status = status;
        return LoadAsync();
    }

    private async Task BeginCreateAsync()
    {
        var exams = await Client.GetExamsAsync();
        _exams = exams.Data ?? [];

        if (!exams.IsSuccess)
        {
            Snackbar.Add(exams.Message ?? "Published exams could not be listed.", Severity.Warning);
        }

        _create = new CreateBatchRequest
        {
            ExamId = _exams.Count == 1 ? _exams[0].ExamId : Guid.Empty,
            SittingDate = _exams.Count == 1 ? _exams[0].ScheduledOn : null
        };

        _creating = true;
    }

    private void OnSittingDateChanged(DateTime? value)
    {
        _create.SittingDate = value is { } date ? DateOnly.FromDateTime(date) : null;
    }

    private async Task CreateAsync()
    {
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
