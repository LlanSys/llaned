using Microsoft.AspNetCore.Components;

namespace LE.UI.Blazor.Features.ControlPlane.Billing.Components;

/// <summary>A date picker for whole billing days or months, which have no time zone.</summary>
public partial class BillingDateField
{
    [Parameter]
    public DateOnly? Value
    {
        get; set;
    }

    [Parameter]
    public EventCallback<DateOnly?> ValueChanged
    {
        get; set;
    }

    [Parameter]
    [EditorRequired]
    public string Label { get; set; } = string.Empty;

    [Parameter]
    public bool MonthOnly
    {
        get; set;
    }

    [Parameter]
    public bool Clearable
    {
        get; set;
    }

    private Task ChangeAsync(DateTime? value)
    {
        return ValueChanged.InvokeAsync(value is { } date ? DateOnly.FromDateTime(date) : null);
    }
}
