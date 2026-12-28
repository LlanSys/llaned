using LE.SharedKernel.Features.ControlPlane.Billing.Dtos;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace LE.UI.Blazor.Features.ControlPlane.Billing.Dialogs;

public partial class PlanVersionsDialog
{
    private int _page = 1;

    [CascadingParameter]
    private IMudDialogInstance Dialog { get; set; } = default!;

    [Parameter]
    [EditorRequired]
    public PricePlanResponse Plan { get; set; } = default!;

    [Parameter]
    public bool ShowMargins
    {
        get; set;
    }

    private IEnumerable<PricePlanVersionResponse> VisibleVersions => Plan.Versions.Skip((_page - 1) * Presentation.PageSize).Take(Presentation.PageSize);

    private void ShowPage(int page)
    {
        _page = page;
    }

    private string Optional(decimal? value)
    {
        return value is { } number ? Presentation.Number(number, "#,##0.##") : "—";
    }

    private void Close()
    {
        Dialog.Cancel();
    }
}
