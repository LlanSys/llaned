namespace LE.SharedKernel.Features.ControlPlane.Billing.Dtos;

/// <summary>An invoice or credit note in a list. Number is null until it is issued. EmailState and LeftToPay are null before that too, and a credit note has nothing to pay.</summary>
public sealed record InvoiceResponse(
    Guid Id,
    string Kind,
    string State,
    string? Number,
    Guid AccountId,
    string ClientName,
    DateOnly StartsOn,
    DateOnly EndsOn,
    string Currency,
    decimal Total,
    decimal? LeftToPay,
    DateOnly? IssuedOn,
    DateOnly? DueOn,
    bool NeedsCheck,
    string? EmailState);
