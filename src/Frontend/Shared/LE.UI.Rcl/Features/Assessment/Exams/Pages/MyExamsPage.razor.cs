using LE.SharedKernel.Features.AcademicRegistry;
using LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;
using LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;
using LE.SharedKernel.Features.Assessment.Exams.Dtos;
using LE.SharedKernel.Validation.Features.Assessment.Validators;
using LE.UI.Rcl.Features.AcademicRegistry.Common.Services;
using LE.UI.Rcl.Features.AcademicRegistry.Offerings.Services;
using LE.UI.Rcl.Features.Assessment.Exams.Services;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace LE.UI.Rcl.Features.Assessment.Exams.Pages;

public partial class MyExamsPage
{
    private readonly ExamRequestValidator _validator = new();
    private IReadOnlyList<ExamSummaryResponse> _items = [];
    private IReadOnlyList<OfferingResponse> _offerings = [];
    private ExamRequest _create = new();
    private string? _status;
    private bool _creating;
    private int _page = 1;
    private int _total;
    private bool _loading;
    private bool _saving;

    [Inject]
    private IExamsClient Client { get; set; } = default!;

    [Inject]
    private ICourseOfferingsClient Offerings { get; set; } = default!;

    [Inject]
    private IAcademicAccess Access { get; set; } = default!;

    [Inject]
    private IAcademicPresentation Presentation { get; set; } = default!;

    [Inject]
    private NavigationManager Navigation { get; set; } = default!;

    [Inject]
    private ISnackbar Snackbar { get; set; } = default!;

    protected override Task OnInitializedAsync()
    {
        return LoadAsync();
    }

    private async Task LoadAsync()
    {
        _loading = true;
        var response = await Client.GetExamsAsync(_status, _page, Presentation.PageSize);
        _loading = false;

        if (response.IsSuccess && response.Data is not null)
        {
            _items = response.Data.Items;
            _total = response.Data.TotalRecords;
            _page = response.Data.Page;
        }
        else
        {
            Snackbar.Add(response.Message ?? "Could not load exams.", Severity.Warning);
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
        if (_offerings.Count == 0)
        {
            var offerings = await Offerings.GetOfferingsAsync(new AcademicListQuery { PageSize = AcademicOptions.MaxPageSize });
            _offerings = offerings.Data?.Items.Where(item => item.Status != "Closed").ToList() ?? [];

            if (!offerings.IsSuccess)
            {
                Snackbar.Add("Course offerings could not be listed. You need Course Offerings view access to create exams.", Severity.Warning);
            }
        }

        _create = new ExamRequest();
        _creating = true;
    }

    private async Task CreateAsync()
    {
        var validation = await _validator.ValidateAsync(_create);

        if (_create.CourseOfferingId == Guid.Empty)
        {
            Snackbar.Add("Choose a course offering.", Severity.Warning);
            return;
        }

        if (!validation.IsValid)
        {
            Snackbar.Add(validation.Errors[0].ErrorMessage, Severity.Warning);
            return;
        }

        _saving = true;
        var response = await Client.CreateExamAsync(_create);
        _saving = false;
        Snackbar.Add(response.Message ?? (response.IsSuccess ? "Exam created." : "Could not create the exam."),
            response.IsSuccess ? Severity.Success : Severity.Error);

        if (response.IsSuccess && response.Data is not null)
        {
            Navigation.NavigateTo($"/assessment/exams/{response.Data.Summary.Id}");
        }
    }
}
