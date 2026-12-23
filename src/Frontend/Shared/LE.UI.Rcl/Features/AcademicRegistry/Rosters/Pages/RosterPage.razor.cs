using LE.SharedKernel.Features.AcademicRegistry;
using LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;
using LE.SharedKernel.Features.AcademicRegistry.Rosters.Dtos;
using LE.SharedKernel.Validation.Features.AcademicRegistry.Rosters.Validators;
using LE.UI.Rcl.Features.AcademicRegistry.Common.Services;
using LE.UI.Rcl.Features.AcademicRegistry.Offerings.Services;
using LE.UI.Rcl.Features.AcademicRegistry.Rosters.Services;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace LE.UI.Rcl.Features.AcademicRegistry.Rosters.Pages;

public partial class RosterPage
{
    private readonly AcademicListQuery _query = new();
    private readonly EnrollStudentRequestValidator _validator = new();
    private IReadOnlyList<RosterEntryResponse> _items = [];
    private IReadOnlyList<RosterImportSummaryResponse> _imports = [];
    private EnrollStudentRequest _enroll = new();
    private MudForm? _form;
    private string _heading = string.Empty;
    private bool _enrolling;
    private bool _loading;
    private bool _saving;
    private int _total;

    [Parameter]
    public Guid OfferingId { get; set; }

    [Inject]
    private IRosterClient Client { get; set; } = default!;

    [Inject]
    private ICourseOfferingsClient Offerings { get; set; } = default!;

    [Inject]
    private IAcademicAccess Access { get; set; } = default!;

    [Inject]
    private IAcademicPresentation Presentation { get; set; } = default!;

    [Inject]
    private ISnackbar Snackbar { get; set; } = default!;

    private bool CanImport => Access.Can(AcademicRegistryAccess.ImportRosters);

    protected override async Task OnParametersSetAsync()
    {
        if (Access.Can(AcademicRegistryAccess.ViewOfferings))
        {
            var offering = await Offerings.GetOfferingAsync(OfferingId);

            if (offering.IsSuccess && offering.Data is not null)
            {
                var item = offering.Data.Offering;
                _heading = $"· {item.CourseCode} · {item.TermName} · Group {item.GroupCode}";
            }
        }

        await LoadAsync();
    }

    private async Task LoadAsync()
    {
        _loading = true;
        _query.PageSize = Presentation.PageSize;
        var response = await Client.GetRosterAsync(OfferingId, _query);
        var imports = await Client.GetImportsAsync(OfferingId);
        _loading = false;
        _imports = imports.Data ?? [];

        if (response.IsSuccess && response.Data is not null)
        {
            _items = response.Data.Items;
            _total = response.Data.TotalRecords;
        }
        else
        {
            Snackbar.Add(response.Message ?? "Could not load the roster.", Severity.Warning);
        }
    }

    private Task SearchAsync(string? search)
    {
        _query.Search = search;
        _query.Page = 1;
        return LoadAsync();
    }

    private Task FilterAsync(string? status)
    {
        _query.Status = status;
        _query.Page = 1;
        return LoadAsync();
    }

    private Task PageAsync(int page)
    {
        _query.Page = page;
        return LoadAsync();
    }

    private Task OnImportedAsync()
    {
        return LoadAsync();
    }

    private async Task EnrollAsync()
    {
        if (_form is not null)
        {
            await _form.ValidateAsync();

            if (!_form.IsValid)
            {
                return;
            }
        }

        _saving = true;
        var response = await Client.EnrollAsync(OfferingId, _enroll);
        _saving = false;
        Snackbar.Add(response.Message ?? (response.IsSuccess ? "Student enrolled." : "Could not enroll the student."),
            response.IsSuccess ? Severity.Success : Severity.Error);

        if (response.IsSuccess)
        {
            _enroll = new EnrollStudentRequest();
            _enrolling = false;
            await LoadAsync();
        }
    }

    private async Task WithdrawAsync(Guid studentId)
    {
        var response = await Client.WithdrawAsync(OfferingId, studentId);
        Snackbar.Add(response.Message ?? (response.IsSuccess ? "Student withdrawn." : "Could not withdraw the student."),
            response.IsSuccess ? Severity.Success : Severity.Error);

        if (response.IsSuccess)
        {
            await LoadAsync();
        }
    }
}
