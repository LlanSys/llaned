using LE.SharedKernel.Features.ControlPlane.Billing.Dtos;
using LE.UI.Blazor.Features.ControlPlane.Billing.Components;
using Microsoft.AspNetCore.Components;

namespace LE.UI.Blazor.Features.ControlPlane.Billing.Dialogs;

public partial class AssignPlanDialog
{
    private PricePlanResponse? _plan;
    private DateOnly? _startsOn = Today;
    private decimal _discount;

    [Parameter]
    [EditorRequired]
    public BillingAccountResponse Account { get; set; } = default!;

    private string Hint => $"Choose a {BillingText.PeriodKind(Account.PeriodKind).ToLowerInvariant()} plan in {Account.Currency}. The client gets its newest version. "
        + "A plan that starts during a period applies from the next one, except for the client's first plan.";

    private static string Describe(PricePlanResponse plan)
    {
        return $"{plan.Currency}, {BillingText.PeriodKind(plan.PeriodKind)}, version {plan.Versions[0].Number}{(plan.IsRetired ? ", retired" : string.Empty)}";
    }

    private Task SaveAsync()
    {
        return SubmitAsync<Guid>(HttpMethod.Post, $"accounts/{Account.Id}/plans", new AssignAccountPlanRequest(_plan!.Id, _startsOn!.Value, _discount, Reason));
    }
}
