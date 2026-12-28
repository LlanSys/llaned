namespace LE.SharedKernel.Features.ControlPlane.Billing.Dtos;

public sealed record BillingAccountResponse(
    Guid Id,
    string LegalName,
    string? TaxPin,
    IReadOnlyList<string> BillingEmails,
    string Currency,
    string PeriodKind,
    int PaymentDays,
    bool AutomaticSending,
    DateOnly? EndsOn,
    int Workspaces,
    string? CurrentPlan,
    bool HasPlan,
    string Version);
