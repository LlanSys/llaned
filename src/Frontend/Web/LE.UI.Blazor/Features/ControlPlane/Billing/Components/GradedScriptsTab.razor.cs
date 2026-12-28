using System.Globalization;
using LE.SharedKernel.Features.ControlPlane.Billing.Dtos;

namespace LE.UI.Blazor.Features.ControlPlane.Billing.Components;

public partial class GradedScriptsTab
{
    private static readonly string[] StopAction = ["Stop Counting"];
    private static readonly string[] RestoreAction = ["Count Again"];

    private DateOnly? _month;

    protected override string Path => "usage/scripts";

    protected override (string Key, string? Value)[] Filters => [("search", Search), ("month", _month?.ToString("O", CultureInfo.InvariantCulture))];

    private Task ChangeMonthAsync(DateOnly? month)
    {
        _month = month;
        return PageAsync(1);
    }

    private Task ReverseAsync(BillableScriptResponse script)
    {
        return ConfirmAsync(script.IsCharged ? "Stop Counting This Script" : "Count This Script Again",
            script.IsCharged ? "The recorded entry stays as it is, and an entry that takes it away is added beside it." : "An entry that adds the script back is added.",
            $"usage/scripts/{script.Id}/reverse");
    }
}
