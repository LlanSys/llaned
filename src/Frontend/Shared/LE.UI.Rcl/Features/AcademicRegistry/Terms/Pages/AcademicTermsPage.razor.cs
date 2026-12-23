using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry;
using LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;
using LE.SharedKernel.Features.AcademicRegistry.Terms.Dtos;
using LE.SharedKernel.Validation.Features.AcademicRegistry.Terms.Validators;
using LE.UI.Rcl.Features.AcademicRegistry.Common.Services;
using LE.UI.Rcl.Features.AcademicRegistry.Terms.Services;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace LE.UI.Rcl.Features.AcademicRegistry.Terms.Pages;

public partial class AcademicTermsPage
{
    private readonly AcademicListQuery _query = new();
    private readonly TermRequestValidator _validator = new();
    private IReadOnlyList<TermResponse> _items = [];
    private TermRequest _model = new();
    private DateTime? _startsOn;
    private DateTime? _endsOn;
    private MudForm? _form;
    private Guid? _editId;
    private bool _editing;
    private bool _loading;
    private bool _saving;
    private int _total;

    [Inject]
    private IAcademicTermsClient Client { get; set; } = default!;

    [Inject]
    private IAcademicAccess Access { get; set; } = default!;

    [Inject]
    private IAcademicPresentation Presentation { get; set; } = default!;

    [Inject]
    private ISnackbar Snackbar { get; set; } = default!;

    private bool CanManage => Access.Can(AcademicRegistryAccess.ManageStructure);

    protected override Task OnInitializedAsync()
    {
        return LoadAsync();
    }

    private static Color StatusColor(string status)
    {
        return status switch
        {
            "Active" => Color.Success,
            "Closed" => Color.Default,
            _ => Color.Info
        };
    }

    private async Task LoadAsync()
    {
        _loading = true;
        _query.PageSize = Presentation.PageSize;
        var response = await Client.GetTermsAsync(_query);
        _loading = false;

        if (response.IsSuccess && response.Data is not null)
        {
            _items = response.Data.Items;
            _total = response.Data.TotalRecords;
        }
        else
        {
            Snackbar.Add(response.Message ?? "Could not load terms.", Severity.Warning);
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

    private void BeginCreate()
    {
        _editId = null;
        _model = new TermRequest();
        _startsOn = null;
        _endsOn = null;
        _editing = true;
    }

    private void Edit(TermResponse item)
    {
        _editId = item.Id;
        _model = new TermRequest { Name = item.Name, Kind = item.Kind, StartsOn = item.StartsOn, EndsOn = item.EndsOn };
        _startsOn = item.StartsOn.ToDateTime(TimeOnly.MinValue);
        _endsOn = item.EndsOn.ToDateTime(TimeOnly.MinValue);
        _editing = true;
    }

    private async Task SaveAsync()
    {
        _model.StartsOn = _startsOn is { } starts ? DateOnly.FromDateTime(starts) : default;
        _model.EndsOn = _endsOn is { } ends ? DateOnly.FromDateTime(ends) : default;
        var validation = await _validator.ValidateAsync(_model);

        if (!validation.IsValid)
        {
            Snackbar.Add(validation.Errors[0].ErrorMessage, Severity.Warning);
            return;
        }

        _saving = true;
        var response = await Client.SaveTermAsync(_editId, _model);
        _saving = false;
        await ReportAsync(response, "Saved.", "Could not save.");

        if (response.IsSuccess)
        {
            _editing = false;
        }
    }

    private async Task ActivateAsync(Guid id)
    {
        await ReportAsync(await Client.ActivateTermAsync(id), "Term activated.", "Could not activate the term.");
    }

    private async Task CloseAsync(Guid id)
    {
        await ReportAsync(await Client.CloseTermAsync(id), "Term closed.", "Could not close the term.");
    }

    private async Task ReportAsync(AppResponse<TermResponse> response, string success, string failure)
    {
        Snackbar.Add(response.Message ?? (response.IsSuccess ? success : failure), response.IsSuccess ? Severity.Success : Severity.Error);

        if (response.IsSuccess)
        {
            await LoadAsync();
        }
    }
}
