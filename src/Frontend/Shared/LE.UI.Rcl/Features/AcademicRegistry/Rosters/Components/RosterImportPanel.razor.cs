using LE.SharedKernel.Features.AcademicRegistry.Rosters;
using LE.SharedKernel.Features.AcademicRegistry.Rosters.Dtos;
using LE.UI.Rcl.Features.AcademicRegistry.Rosters.Services;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using MudBlazor;

namespace LE.UI.Rcl.Features.AcademicRegistry.Rosters.Components;

public partial class RosterImportPanel
{
    private RosterImportReport? _report;
    private bool _importing;

    [Parameter]
    public Guid OfferingId { get; set; }

    [Parameter]
    public EventCallback Imported { get; set; }

    [Inject]
    private IRosterClient Client { get; set; } = default!;

    [Inject]
    private ISnackbar Snackbar { get; set; } = default!;

    private static string TemplateHref => "data:text/csv;charset=utf-8," + Uri.EscapeDataString(RosterCsvFormat.Template);

    private async Task OnFileSelected(InputFileChangeEventArgs args)
    {
        var file = args.File;

        if (file.Size > RosterCsvFormat.MaxBytes)
        {
            Snackbar.Add("The file is larger than 2 MB.", Severity.Warning);
            return;
        }

        _importing = true;
        _report = null;
        await using var content = file.OpenReadStream(RosterCsvFormat.MaxBytes);
        var response = await Client.ImportAsync(OfferingId, content, file.Name);
        _importing = false;

        if (response.IsSuccess && response.Data is not null)
        {
            _report = response.Data;
            Snackbar.Add(response.Message ?? "Import finished.", _report.Applied ? Severity.Success : Severity.Warning);

            if (_report.Applied)
            {
                await Imported.InvokeAsync();
            }
        }
        else
        {
            Snackbar.Add(response.Message ?? "Could not import the file.", Severity.Error);
        }
    }
}
