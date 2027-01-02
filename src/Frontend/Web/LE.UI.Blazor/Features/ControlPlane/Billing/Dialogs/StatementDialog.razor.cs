using LE.SharedKernel.Features.ControlPlane.Billing.Dtos;
using LE.UI.Blazor.Features.ControlPlane.Billing.Components;
using Microsoft.AspNetCore.Components;
using Microsoft.JSInterop;

namespace LE.UI.Blazor.Features.ControlPlane.Billing.Dialogs;

public partial class StatementDialog
{
    private DateOnly? _startsOn = new DateOnly(Today.Year, 1, 1);
    private DateOnly? _endsOn = Today;
    private bool _previewing;

    [Parameter]
    [EditorRequired]
    public BillingAccountResponse Account { get; set; } = default!;

    [Inject]
    private IJSRuntime JS { get; set; } = default!;

    private string Hint => $"Email {Account.LegalName} a list of its invoices, credit notes and payments between two days, with its balance. It goes to {string.Join(", ", Account.BillingEmails)}.";

    private async Task PreviewAsync()
    {
        _previewing = true;
        Error = await BillingPdf.DownloadAsync(Api, JS, $"payments/statements/{Account.Id}/preview?startsOn={_startsOn:yyyy-MM-dd}&endsOn={_endsOn:yyyy-MM-dd}", $"statement-{_startsOn:yyyy-MM-dd}-to-{_endsOn:yyyy-MM-dd}.pdf", CancellationToken.None);
        _previewing = false;
    }

    private Task SendAsync()
    {
        return SubmitAsync<bool>(HttpMethod.Post, $"payments/statements/{Account.Id}", new SendStatementRequest(_startsOn!.Value, _endsOn!.Value));
    }
}
