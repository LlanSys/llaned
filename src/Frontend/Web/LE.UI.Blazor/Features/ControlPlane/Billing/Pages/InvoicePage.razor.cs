using LE.SharedKernel.Features.ControlPlane;
using LE.SharedKernel.Features.ControlPlane.Billing;
using LE.SharedKernel.Features.ControlPlane.Billing.Dtos;
using LE.UI.Blazor.Features.ControlPlane.Billing.Components;
using LE.UI.Blazor.Features.ControlPlane.Billing.Dialogs;
using LE.UI.Blazor.Features.IAM.Users.Contracts.Interfaces;
using LE.UI.Blazor.Features.Shared.BackendApi.Contracts.Interfaces;
using LE.UI.Blazor.Features.Shared.Messaging;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;
using MudBlazor;

namespace LE.UI.Blazor.Features.ControlPlane.Billing.Pages;

/// <summary>One invoice or credit note: what it charges, where it is, and what staff can do next.</summary>
public partial class InvoicePage : IDisposable
{
    private readonly CancellationTokenSource _lifetime = new();
    private InvoiceDetailResponse? _detail;
    private string? _error;
    private bool _downloading;

    [Parameter]
    public Guid Id
    {
        get; set;
    }

    [Inject]
    private IBackendApiClient Api { get; set; } = default!;

    [Inject]
    private IDialogService Dialogs { get; set; } = default!;

    [Inject]
    private IAuthSession Session { get; set; } = default!;

    [Inject]
    private IJSRuntime JS { get; set; } = default!;

    private bool CanIssue => Session.HasPermission(PlatformPermissions.IssueInvoices);

    private bool CanRecord => Session.HasPermission(PlatformPermissions.RecordPayments);

    private bool IsCreditNote => _detail?.Invoice.Kind == BillingChoices.CreditNote;

    private string Title => _detail is null ? "Invoice" : $"{(IsCreditNote ? "Credit Note" : "Invoice")} {_detail.Invoice.Number ?? "(Not Issued)"}";

    private string Amount => $"{_detail!.Invoice.Currency} {Presentation.Number(_detail.Invoice.Total)}";

    protected override Task OnParametersSetAsync()
    {
        return _detail?.Invoice.Id == Id ? Task.CompletedTask : LoadAsync();
    }

    public void Dispose()
    {
        _lifetime.Cancel();
        _lifetime.Dispose();
    }

    private async Task LoadAsync()
    {
        try
        {
            var result = await Api.SendAsync<InvoiceDetailResponse>(HttpMethod.Get, $"api/v1/control-plane/billing/invoices/{Id}", cancellationToken: _lifetime.Token);
            _detail = result.IsSuccess ? result.Data : null;
            _error = result.IsSuccess ? null : UserMessageSanitizer.Normalize(result.Message, "The invoice could not be loaded.");
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
            // The page was closed while it was loading.
        }
    }

    private IEnumerable<(string Label, string Value)> Facts(InvoiceDetailResponse detail)
    {
        var invoice = detail.Invoice;
        yield return ("Status", BillingText.InvoiceState(invoice.State));
        yield return ("Client", invoice.ClientName);
        yield return ("KRA PIN", detail.ClientTaxPin ?? "Not Set");
        yield return ("Period", $"{Presentation.FormatDate(invoice.StartsOn)} to {Presentation.FormatDate(invoice.EndsOn)}");
        yield return ("Workspaces", detail.Workspaces.Count > 0 ? string.Join(", ", detail.Workspaces) : "None");
        yield return ("Price Plan", detail.PlanName ?? "None");
        yield return ("Scripts Counted", Presentation.Number(detail.Scripts, "N0"));

        if (invoice.State == BillingChoices.Draft)
        {
            yield return ("Calculated", Presentation.Format(detail.CalculatedAt));
        }

        if (invoice.IssuedOn is { } issued)
        {
            yield return ("Issued", Presentation.FormatDate(issued));
        }

        if (invoice.DueOn is { } due)
        {
            yield return ("Due", Presentation.FormatDate(due));
        }

        if (invoice.LeftToPay is { } left)
        {
            yield return ("Left To Pay", $"{invoice.Currency} {Presentation.Number(left)}");
            yield return ("Paid", Presentation.Number(detail.Paid));

            if (detail.Credited > 0)
            {
                yield return ("Credited", Presentation.Number(detail.Credited));
            }
        }

        if (detail.TaxReference is { } reference)
        {
            yield return ("Tax Reference", reference);
        }

        if (detail.RelatedNumber is { } related)
        {
            yield return (IsCreditNote ? "Credits Invoice" : "Credited By", related);
        }
    }

    private IEnumerable<InvoiceAction> PaymentActions(InvoiceDetailResponse detail)
    {
        if (detail.Invoice.LeftToPay > 0)
        {
            yield return new InvoiceAction("Record Payment", Icons.Material.Filled.Payments, Color.Success, true, RecordPaymentAsync);

            if (detail.AvailableCredit > 0)
            {
                yield return new InvoiceAction("Use Credit", Icons.Material.Filled.Savings, Color.Primary, false, UseCreditAsync);
            }
        }

        if (detail.Payments.Count > 0)
        {
            yield return new InvoiceAction("Take Payments Off", Icons.Material.Filled.LinkOff, Color.Primary, false, ReleaseAsync);
        }
    }

    private IEnumerable<InvoiceAction> Actions(InvoiceDetailResponse detail)
    {
        var state = detail.Invoice.State;

        if (state == BillingChoices.Draft)
        {
            if (detail.ApprovalProblem is null)
            {
                yield return new InvoiceAction(detail.NeedsTaxReference ? "Approve" : "Approve And Issue", Icons.Material.Filled.Check, Color.Success, true, ApproveAsync);
            }

            yield return new InvoiceAction("Calculate Again", Icons.Material.Filled.Refresh, Color.Primary, false, RecalculateAsync);
        }

        if (state == BillingChoices.Approved)
        {
            yield return new InvoiceAction("Issue", Icons.Material.Filled.Send, Color.Success, true, IssueAsync);
        }

        if (state is BillingChoices.Draft or BillingChoices.Approved)
        {
            yield return new InvoiceAction("Discard", Icons.Material.Filled.Delete, Color.Error, false, DiscardAsync);
        }

        if (detail.Invoice.Number is not null)
        {
            yield return new InvoiceAction("Send Again", Icons.Material.Filled.Email, Color.Primary, false, SendAsync);
        }

        if (state is BillingChoices.Issued or BillingChoices.PartlyPaid && !IsCreditNote)
        {
            yield return new InvoiceAction("Credit", Icons.Material.Filled.Undo, Color.Error, false, CreditAsync);
        }
    }

    private Task ApproveAsync()
    {
        var version = _detail!.Version;
        var next = _detail.NeedsTaxReference ? "It waits for its eTIMS or accounting reference before it is issued." : "It gets its number and is emailed to the client. After that it cannot be edited.";
        return OpenAsync("Approve Invoice", $"Approve {Amount} for {_detail.Invoice.ClientName}? {next}", "approve", "Approve", body: (_, _) => new ApproveInvoiceRequest(version));
    }

    private Task RecalculateAsync()
    {
        return OpenAsync("Calculate Again", "Use the rates, tax codes and usage recorded by now? The draft's current figures are replaced.", "recalculate", "Calculate");
    }

    private Task IssueAsync()
    {
        return OpenAsync("Issue Invoice", $"Issue {Amount} to {_detail!.Invoice.ClientName}? It gets its number and is emailed to the client. After that it cannot be edited.", "issue", "Issue",
            asksReference: _detail.NeedsTaxReference, body: (_, reference) => new IssueInvoiceRequest(reference));
    }

    private Task DiscardAsync()
    {
        return OpenAsync("Discard Invoice", "Discard this invoice? The client never sees it. Its period opens again and is invoiced only when staff create a new draft.", "discard", "Discard",
            asksReason: true, body: (reason, _) => new BillingReasonRequest(reason));
    }

    private Task CreditAsync()
    {
        var isWhole = _detail!.Paid == 0;
        var amount = $"{_detail.Invoice.Currency} {Presentation.Number(_detail.Invoice.LeftToPay ?? 0m)}";
        var next = isWhole
            ? "The period opens again, so staff can create a corrected invoice."
            : "What was paid stays charged and the balance is not charged again. To correct the whole invoice, take its payments off first.";

        return OpenAsync("Credit Invoice", $"Take back {(isWhole ? $"{_detail.Invoice.Number} in full" : $"the balance of {_detail.Invoice.Number}")}? A credit note for {amount} is issued and emailed to the client. {next}",
            "credit", "Issue Credit Note", asksReason: true, asksReference: _detail.NeedsTaxReference, body: (reason, reference) => new CreditInvoiceRequest(reason, reference),
            warning: _detail.RecordedPayments ? "You also recorded payments for this client. If you can, ask a colleague to issue its credit notes." : null);
    }

    private async Task RecordPaymentAsync()
    {
        var dialog = await Dialogs.ShowAsync<RecordPaymentDialog>("Record Payment", new DialogParameters<RecordPaymentDialog>
        {
            { dialog => dialog.AccountId, _detail!.Invoice.AccountId },
            { dialog => dialog.InvoiceId, Id }
        }, new DialogOptions { FullWidth = true, MaxWidth = MaxWidth.Medium });

        await dialog.Result;

        if (!_lifetime.IsCancellationRequested)
        {
            await LoadAsync();
        }
    }

    private Task UseCreditAsync()
    {
        return OpenAsync("Use Credit", $"Pay {_detail!.Invoice.Number} from the client's credit of {_detail.Invoice.Currency} {Presentation.Number(_detail.AvailableCredit)}?", $"payments/use-credit/{Id}", "Use Credit",
            asksReason: true, body: (reason, _) => new BillingReasonRequest(reason));
    }

    private Task ReleaseAsync()
    {
        return OpenAsync("Take Payments Off", $"Take every payment off {_detail!.Invoice.Number}? The invoice is owed again and the money is kept as the client's credit. Do this before crediting an invoice that was paid.",
            $"payments/release/{Id}", "Take Off", asksReason: true, body: (reason, _) => new BillingReasonRequest(reason));
    }

    private Task SendAsync()
    {
        return OpenAsync("Send Again", $"Email {_detail!.Invoice.Number} again to the account's billing addresses?", "send", "Send");
    }

    private async Task OpenAsync(string title, string text, string path, string saveText, bool asksReason = false, bool asksReference = false, Func<string, string?, object>? body = null, string? warning = null)
    {
        var parameters = new DialogParameters<InvoiceActionDialog>
        {
            { dialog => dialog.Text, text },
            { dialog => dialog.Path, path.StartsWith("payments/", StringComparison.Ordinal) ? path : $"invoices/{Id}/{path}" },
            { dialog => dialog.SaveText, saveText },
            { dialog => dialog.Warning, warning },
            { dialog => dialog.AsksReason, asksReason },
            { dialog => dialog.AsksReference, asksReference }
        };

        if (body is not null)
        {
            parameters.Add(dialog => dialog.Body, body);
        }

        var opened = await Dialogs.ShowAsync<InvoiceActionDialog>(title, parameters, new DialogOptions { FullWidth = true, MaxWidth = MaxWidth.Small });
        await opened.Result;

        // Also after a refusal: an approved invoice may be waiting although issuing it failed.
        if (!_lifetime.IsCancellationRequested)
        {
            await LoadAsync();
        }
    }

    private async Task DownloadAsync()
    {
        _downloading = true;

        try
        {
            _error = await BillingPdf.DownloadAsync(Api, JS, $"invoices/{Id}/pdf", $"{_detail!.Invoice.Number}.pdf", _lifetime.Token);
        }
        finally
        {
            _downloading = false;
        }
    }

    private sealed record InvoiceAction(string Label, string Icon, Color Color, bool IsMain, Func<Task> Run);
}
