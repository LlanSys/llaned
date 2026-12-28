namespace LE.SharedKernel.Features.ControlPlane.Billing.Dtos;

/// <summary>Enters a shared cost or a provider bill. The same month, kind and name replaces the earlier figure.</summary>
public sealed record RecordMonthlyCostRequest(
    DateOnly Month,
    string Kind,
    string Name,
    decimal Amount,
    string Currency,
    string Reason);
