using LE.SharedKernel.Features.AcademicRegistry;
using LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;
using LE.SharedKernel.Features.AcademicRegistry.Structure.Dtos;
using LE.SharedKernel.Validation.Features.AcademicRegistry.Structure.Validators;
using LE.UI.Rcl.Features.AcademicRegistry.Common.Services;
using LE.UI.Rcl.Features.AcademicRegistry.Structure.Services;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace LE.UI.Rcl.Features.AcademicRegistry.Structure.Components;

public partial class DepartmentsTab
{
    private readonly AcademicListQuery _query = new();
    private readonly DepartmentRequestValidator _validator = new();
    private IReadOnlyList<DepartmentResponse> _items = [];
    private IReadOnlyList<FacultyResponse> _faculties = [];
    private IReadOnlyDictionary<string, AcademicUser> _users = new Dictionary<string, AcademicUser>();
    private DepartmentRequest _model = new();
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
    private IAcademicUserDirectory Users { get; set; } = default!;

    [Inject]
    private ISnackbar Snackbar { get; set; } = default!;

    private bool CanManage => Access.Can(AcademicRegistryAccess.ManageStructure);

    public async Task BeginCreateAsync()
    {
        await LoadFacultiesAsync();
        _editId = null;
        _model = new DepartmentRequest { FacultyId = _query.ParentId ?? Guid.Empty };
        _editing = true;
        StateHasChanged();
    }

    protected override async Task OnInitializedAsync()
    {
        await LoadFacultiesAsync();
        await LoadAsync();
    }

    private async Task LoadFacultiesAsync()
    {
        var response = await Client.GetFacultiesAsync(new AcademicListQuery { PageSize = AcademicOptions.MaxPageSize });
        _faculties = response.Data?.Items ?? [];
    }

    private async Task LoadAsync()
    {
        _loading = true;
        _query.PageSize = Presentation.PageSize;
        var response = await Client.GetDepartmentsAsync(_query);
        _loading = false;

        if (response.IsSuccess && response.Data is not null)
        {
            _items = response.Data.Items;
            _total = response.Data.TotalRecords;
            var ids = _items.Select(item => item.HeadOfDepartmentUserId).OfType<string>().Distinct().ToList();
            _users = await Users.ResolveAsync(ids, CancellationToken.None);
        }
        else
        {
            Snackbar.Add(response.Message ?? "Could not load departments.", Severity.Warning);
        }
    }

    private string FacultyCode(Guid id)
    {
        return _faculties.FirstOrDefault(item => item.Id == id)?.Code ?? string.Empty;
    }

    private Task SearchAsync(string? search)
    {
        _query.Search = search;
        _query.Page = 1;
        return LoadAsync();
    }

    private Task FilterAsync(Guid? facultyId)
    {
        _query.ParentId = facultyId;
        _query.Page = 1;
        return LoadAsync();
    }

    private Task PageAsync(int page)
    {
        _query.Page = page;
        return LoadAsync();
    }

    private void Edit(DepartmentResponse item)
    {
        _editId = item.Id;
        _model = new DepartmentRequest
        {
            FacultyId = item.FacultyId,
            Code = item.Code,
            Name = item.Name,
            HeadOfDepartmentUserId = item.HeadOfDepartmentUserId
        };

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
        var response = await Client.SaveDepartmentAsync(_editId, _model);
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
        var response = await Client.ArchiveDepartmentAsync(id);
        Snackbar.Add(response.Message ?? (response.IsSuccess ? "Archived." : "Could not archive."), response.IsSuccess ? Severity.Success : Severity.Error);

        if (response.IsSuccess)
        {
            await LoadAsync();
        }
    }

    private string FacultyLabel(Guid id)
    {
        var item = _faculties.FirstOrDefault(entry => entry.Id == id);
        return id == Guid.Empty || item is null ? string.Empty : $"{item.Code} · {item.Name}";
    }

    private string UserName(string? userId)
    {
        if (string.IsNullOrEmpty(userId))
        {
            return string.Empty;
        }

        return _users.TryGetValue(userId, out var user) ? user.Label : "Unknown user";
    }
}
