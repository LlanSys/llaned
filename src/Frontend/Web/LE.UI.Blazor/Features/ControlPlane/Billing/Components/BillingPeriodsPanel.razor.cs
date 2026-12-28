using LE.SharedKernel.Features.ControlPlane.Billing;
using LE.SharedKernel.Features.ControlPlane.Billing.Dtos;
using LE.UI.Blazor.Features.ControlPlane.Billing.Dialogs;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace LE.UI.Blazor.Features.ControlPlane.Billing.Components;

/// <summary>An account's billing periods, and what each would be charged. Terms are entered here.</summary>
public partial class BillingPeriodsPanel
{
    [Parameter]
    [EditorRequired]
    public BillingAccountResponse Account { get; set; } = default!;

    protected override string Path => $"accounts/{Account.Id}/periods";

    protected override (string Key, string? Value)[] Filters => [];

    private bool IsTermly => string.Equals(Account.PeriodKind, BillingChoices.Term, StringComparison.Ordinal);

    private bool CanEditTerms => CanManage && IsTermly;

    /// <summary>For the page, after a plan or contract date changed which periods exist.</summary>
    public async Task RefreshAsync()
    {
        await ReloadAsync();
        StateHasChanged();
    }

    private Task PreviewAsync(BillingPeriodResponse period)
    {
        return OpenAsync("Calculated Charge", new DialogParameters<InvoicePreviewDialog>
        {
            { dialog => dialog.AccountId, Account.Id },
            { dialog => dialog.PeriodId, period.Id }
        }, MaxWidth.Medium);
    }

    private Task EditAsync(BillingPeriodResponse? term)
    {
        return OpenAsync(term is null ? "Add Term" : "Edit Term", new DialogParameters<BillingTermDialog>
        {
            { dialog => dialog.AccountId, Account.Id },
            { dialog => dialog.Term, term }
        });
    }

    private Task RemoveAsync(BillingPeriodResponse term)
    {
        return ConfirmAsync("Remove Term", $"Remove the term {Presentation.FormatDate(term.StartsOn)} to {Presentation.FormatDate(term.EndsOn)}?", $"accounts/{Account.Id}/periods/{term.Id}/remove");
    }
}
