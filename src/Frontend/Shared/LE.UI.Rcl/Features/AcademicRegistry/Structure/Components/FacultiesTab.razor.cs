using LE.SharedKernel.Features.AcademicRegistry;
using LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;
using LE.SharedKernel.Features.AcademicRegistry.Structure.Dtos;
using LE.SharedKernel.Validation.Features.AcademicRegistry.Structure.Validators;
using LE.UI.Rcl.Features.AcademicRegistry.Common.Services;
using LE.UI.Rcl.Features.AcademicRegistry.Structure.Services;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace LE.UI.Rcl.Features.AcademicRegistry.Structure.Components;

public partial class FacultiesTab
{
    private readonly AcademicListQuery _query = new();
    private readonly FacultyRequestValidator _validator = new();
    private IReadOnlyList<FacultyResponse> _items = [];
    private FacultyRequest _model = new();
    private MudForm? _form;
    private Guid? _editId;
    private bool _editing;
    private bool _loading;
    private bool _saving;
    private int _total;

    [Inject]
    private IAcademicPresentation Presentation { get; set; } = default!;

    [Inject]
    private IAcademicStructureClient Client { get; set; } = default!;

    [Inject]
    private IAcademicAccess Access { get; set; } = default!;

    [Inject]
    private ISnackbar Snackbar { get; set; } = default!;

    private bool CanManage => Access.Can(AcademicRegistryAccess.ManageStructure);

    public Task BeginCreateAsync()
    {
        _editId = null;
        _model = new FacultyRequest();
        _editing = true;
        StateHasChanged();
        return Task.CompletedTask;
    }

    protected override Task OnInitializedAsync()
    {
        return LoadAsync();
    }

    private async Task LoadAsync()
    {
        _loading = true;
        _query.PageSize = Presentation.PageSize;
        var response = await Client.GetFacultiesAsync(_query);
        _loading = false;

        if (response.IsSuccess && response.Data is not null)
        {
            _items = response.Data.Items;
            _total = response.Data.TotalRecords;
        }
        else
        {
            Snackbar.Add(response.Message ?? "Could not load faculties.", Severity.Warning);
        }
    }

    private Task SearchAsync(string? search)
    {
        _query.Search = search;
        _query.Page = 1;
        return LoadAsync();
    }

    private Task PageAsync(int page)
    {
        _query.Page = page;
        return LoadAsync();
    }

    private void Edit(FacultyResponse item)
    {
        _editId = item.Id;
        _model = new FacultyRequest { Code = item.Code, Name = item.Name };
        _editing = true;
    }

    private void Cancel()
    {
        _editing = false;
    }

    private async Task SaveAsync()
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
        var response = await Client.SaveFacultyAsync(_editId, _model);
        _saving = false;
        Snackbar.Add(response.Message ?? (response.IsSuccess ? "Saved." : "Could not save."), response.IsSuccess ? Severity.Success : Severity.Error);

        if (response.IsSuccess)
        {
            _editing = false;
            await LoadAsync();
        }
    }

    private async Task ArchiveAsync(Guid id)
    {
        var response = await Client.ArchiveFacultyAsync(id);
        Snackbar.Add(response.Message ?? (response.IsSuccess ? "Archived." : "Could not archive."), response.IsSuccess ? Severity.Success : Severity.Error);

        if (response.IsSuccess)
        {
            await LoadAsync();
        }
    }
}
