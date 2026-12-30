using LE.SharedKernel.Features.ControlPlane;
using LE.SharedKernel.Features.ControlPlane.Billing;
using LE.SharedKernel.Features.ControlPlane.Billing.Dtos;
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
        yield return ("Status", invoice.State);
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

        if (detail.TaxReference is { } reference)
        {
            yield return ("Tax Reference", reference);
        }

        if (detail.RelatedNumber is { } related)
        {
            yield return (IsCreditNote ? "Credits Invoice" : "Credited By", related);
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

        if (state == BillingChoices.Issued && !IsCreditNote)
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
        return OpenAsync("Credit Invoice", $"Take back {_detail!.Invoice.Number} in full? A credit note for {Amount} is issued and emailed to the client. The period opens again, so staff can create a corrected invoice.",
            "credit", "Issue Credit Note", asksReason: true, asksReference: _detail.NeedsTaxReference, body: (reason, reference) => new CreditInvoiceRequest(reason, reference));
    }

    private Task SendAsync()
    {
        return OpenAsync("Send Again", $"Email {_detail!.Invoice.Number} again to the account's billing addresses?", "send", "Send");
    }

    private async Task OpenAsync(string title, string text, string path, string saveText, bool asksReason = false, bool asksReference = false, Func<string, string?, object>? body = null)
    {
        var parameters = new DialogParameters<InvoiceActionDialog>
        {
            { dialog => dialog.Text, text },
            { dialog => dialog.Path, $"invoices/{Id}/{path}" },
            { dialog => dialog.SaveText, saveText },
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
        _error = null;

        try
        {
            var result = await Api.SendFileAsync($"api/v1/control-plane/billing/invoices/{Id}/pdf", cancellationToken: _lifetime.Token);

            if (result is not { IsSuccess: true, Data: { } file })
            {
                _error = UserMessageSanitizer.Normalize(result.Message, "The PDF could not be downloaded.");
                return;
            }

            await using var module = await JS.InvokeAsync<IJSObjectReference>("import", _lifetime.Token, "./js/documentDownload.js");
            using var stream = new MemoryStream(file.Content, writable: false);
            using var reference = new DotNetStreamReference(stream);
            await module.InvokeVoidAsync("download", _lifetime.Token, $"{_detail!.Invoice.Number}.pdf", file.ContentType, reference);
        }
        catch (JSException)
        {
            _error = "The download could not start. Please try again.";
        }
        catch (OperationCanceledException) when (_lifetime.IsCancellationRequested)
        {
            // The page was closed during the download.
        }
        finally
        {
            _downloading = false;
        }
    }

    private sealed record InvoiceAction(string Label, string Icon, Color Color, bool IsMain, Func<Task> Run);
}
