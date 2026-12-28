using System.Globalization;
using LE.SharedKernel.Features.ControlPlane;
using LE.SharedKernel.Features.ControlPlane.Billing;
using LE.SharedKernel.Features.ControlPlane.Billing.Dtos;
using LE.UI.Blazor.Features.ControlPlane.Billing.Dialogs;
using MudBlazor;

namespace LE.UI.Blazor.Features.ControlPlane.Billing.Components;

public partial class MarginReportTab
{
    private MarginReportResponse? _report;
    private DateOnly? _month = DateOnly.FromDateTime(DateTime.UtcNow);
    private string _currency = BillingChoices.Currencies[0];

    protected override string Path => "margins";

    protected override string Permission => PlatformPermissions.ViewBillingMargins;

    protected override (string Key, string? Value)[] Filters => [("month", _month?.ToString("O", CultureInfo.InvariantCulture)), ("currency", _currency)];

    protected override async Task<(BillingPage<MarginRowResponse>? Page, string? Message)> ReadAsync(string query, CancellationToken cancellationToken)
    {
        var result = await Api.SendAsync<MarginReportResponse>(HttpMethod.Get, Root + Path + query, cancellationToken: cancellationToken);
        _report = result.IsSuccess ? result.Data : null;
        return (_report is { } report ? new BillingPage<MarginRowResponse>(report.Rows, report.Total, report.Page, report.PageSize) : null, result.Message);
    }

    private Task ChangeMonthAsync(DateOnly? month)
    {
        _month = month;
        return PageAsync(1);
    }

    private Task ChangeCurrencyAsync(string currency)
    {
        _currency = currency;
        return PageAsync(1);
    }

    private Task EnterCostAsync()
    {
        return OpenAsync("Enter A Monthly Cost", new DialogParameters<MonthlyCostDialog>
        {
            { dialog => dialog.Month, _month ?? DateOnly.FromDateTime(DateTime.UtcNow) },
            { dialog => dialog.Providers, _report?.Providers ?? [] }
        }, MaxWidth.Medium);
    }

    private string SharedCostText(MarginReportResponse report)
    {
        return report is { SharedCosts: { } costs, SharedCostPerScript: { } perScript }
            ? $"Shared costs {report.Currency} {Presentation.Number(costs)}, which is {Presentation.Number(perScript)} a script."
            : $"Shared costs cannot be shown in {report.Currency} yet.";
    }

    private string Amount(decimal? value)
    {
        return value is { } amount ? Presentation.Number(amount) : "—";
    }
}
