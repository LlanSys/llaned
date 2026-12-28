namespace LE.SharedKernel.Features.ControlPlane.Billing.Dtos;

/// <summary>One page of a billing list, with how many items match in all.</summary>
public sealed record BillingPage<TItem>(IReadOnlyList<TItem> Items, int Total, int Page, int PageSize);
