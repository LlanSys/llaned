namespace LE.SharedKernel.Features.ControlPlane.Billing.Dtos;

/// <summary>Version is the value the account was read with; it is required when changing one.</summary>
public sealed record SaveBillingAccountRequest(
    string LegalName,
    string? TaxPin,
    IReadOnlyList<string> BillingEmails,
    string Currency,
    string PeriodKind,
    int PaymentDays,
    bool AutomaticSending,
    DateOnly? EndsOn,
    string Reason,
    string? Version = null);
