using LE.Domain.Features.ControlPlane.Billing;
using LE.Domain.Features.ControlPlane.Billing.Entities;

namespace LE.Infrastructure.Features.ControlPlane.Billing.Payments;

/// <summary>What a statement prints. A negative balance is the client's credit.</summary>
internal sealed record StatementFigures(BillingAccount Account, BillingRange Days, DateOnly MadeOn, decimal Opening, IReadOnlyList<StatementRow> Rows, IReadOnlyList<(Invoice Invoice, decimal Left)> Open)
{
    public decimal Closing => Opening + Rows.Sum(row => row.Amount);
}

/// <summary>One entry. The amount is what it adds to the balance, so a payment is negative.</summary>
internal sealed record StatementRow(DateOnly Day, DateTimeOffset RecordedAt, string Description, decimal Amount);
