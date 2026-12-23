using LE.SharedKernel.Features.AcademicRegistry;
using LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;
using LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;
using LE.SharedKernel.Features.AcademicRegistry.Structure.Dtos;
using LE.SharedKernel.Features.AcademicRegistry.Terms.Dtos;
using LE.SharedKernel.Validation.Features.AcademicRegistry.Offerings.Validators;
using LE.UI.Rcl.Features.AcademicRegistry.Common.Services;
using LE.UI.Rcl.Features.AcademicRegistry.Offerings.Services;
using LE.UI.Rcl.Features.AcademicRegistry.Structure.Services;
using LE.UI.Rcl.Features.AcademicRegistry.Terms.Services;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace LE.UI.Rcl.Features.AcademicRegistry.Offerings.Pages;

public partial class CourseOfferingsPage
{
    private readonly AcademicListQuery _query = new();
    private readonly CreateOfferingRequestValidator _validator = new();
    private IReadOnlyList<OfferingResponse> _items = [];
    private IReadOnlyList<TermResponse> _terms = [];
    private IReadOnlyList<CourseResponse> _courses = [];
    private CreateOfferingRequest _create = new();
    private OfferingDetailResponse? _selected;
    private bool _creating;
    private bool _loading;
    private bool _saving;
    private int _total;

    [Inject]
    private IAcademicPresentation Presentation { get; set; } = default!;

    [Inject]
    private ICourseOfferingsClient Client { get; set; } = default!;

    [Inject]
    private IAcademicTermsClient Terms { get; set; } = default!;

    [Inject]
    private IAcademicStructureClient Structure { get; set; } = default!;

    [Inject]
    private IAcademicAccess Access { get; set; } = default!;

    [Inject]
    private ISnackbar Snackbar { get; set; } = default!;

    private bool CanManage => Access.Can(AcademicRegistryAccess.ManageOfferings);

    private bool CanViewRoster => Access.Can(AcademicRegistryAccess.ViewRosters);

    protected override async Task OnInitializedAsync()
    {
        var terms = await Terms.GetTermsAsync(new AcademicListQuery { PageSize = AcademicOptions.MaxPageSize });
        _terms = terms.Data?.Items ?? [];
        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        _loading = true;
        _query.PageSize = Presentation.PageSize;
        var response = await Client.GetOfferingsAsync(_query);
        _loading = false;

        if (response.IsSuccess && response.Data is not null)
        {
            _items = response.Data.Items;
            _total = response.Data.TotalRecords;
        }
        else
        {
            Snackbar.Add(response.Message ?? "Could not load offerings.", Severity.Warning);
        }
    }

    private Task SearchAsync(string? search)
    {
        _query.Search = search;
        _query.Page = 1;
        return LoadAsync();
    }

    private Task FilterAsync(Guid? termId)
    {
        _query.ParentId = termId;
        _query.Page = 1;
        return LoadAsync();
    }

    private Task PageAsync(int page)
    {
        _query.Page = page;
        return LoadAsync();
    }

    private async Task BeginCreateAsync()
    {
        if (_courses.Count == 0)
        {
            var courses = await Structure.GetCoursesAsync(new AcademicListQuery { PageSize = AcademicOptions.MaxPageSize });
            _courses = courses.Data?.Items ?? [];
        }

        _create = new CreateOfferingRequest { TermId = _query.ParentId ?? Guid.Empty };
        _creating = true;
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
        var response = await Client.CreateOfferingAsync(_create);
        _saving = false;
        Snackbar.Add(response.Message ?? (response.IsSuccess ? "Offering created." : "Could not create the offering."),
            response.IsSuccess ? Severity.Success : Severity.Error);

        if (response.IsSuccess)
        {
            _creating = false;
            _selected = response.Data;
            await LoadAsync();
        }
    }

    private async Task SelectAsync(Guid id)
    {
        var response = await Client.GetOfferingAsync(id);

        if (response.IsSuccess)
        {
            _selected = response.Data;
        }
        else
        {
            Snackbar.Add(response.Message ?? "Could not load the offering.", Severity.Warning);
        }
    }

    private async Task OnDetailChangedAsync(OfferingDetailResponse detail)
    {
        _selected = detail;
        await LoadAsync();
    }

    private string CourseLabel(Guid id)
    {
        var item = _courses.FirstOrDefault(entry => entry.Id == id);
        return id == Guid.Empty || item is null ? string.Empty : $"{item.Code} · {item.Title}";
    }

    private string TermLabel(Guid id)
    {
        var item = _terms.FirstOrDefault(entry => entry.Id == id);
        return id == Guid.Empty || item is null ? string.Empty : item.Name;
    }
}
