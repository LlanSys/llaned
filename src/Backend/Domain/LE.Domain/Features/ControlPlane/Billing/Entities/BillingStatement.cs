namespace LE.Domain.Features.ControlPlane.Billing.Entities;

/// <summary>A statement as it was emailed to a client. It never changes; a newer one is another row.</summary>
public sealed class BillingStatement
{
    private BillingStatement()
    {
    }

    public Guid Id { get; private set; } = Guid.CreateVersion7();

    public Guid BillingAccountId
    {
        get; private set;
    }

    public DateOnly StartsOn
    {
        get; private set;
    }

    public DateOnly EndsOn
    {
        get; private set;
    }

    public byte[] Content { get; private set; } = [];

    /// <summary>SHA-256 in lowercase hexadecimal.</summary>
    public string Checksum { get; private set; } = string.Empty;

    public DateTimeOffset CreatedAt
    {
        get; private set;
    }

    public string CreatedBy { get; private set; } = string.Empty;

    public bool IsIntact => string.Equals(Checksum, InvoiceFile.Sum(Content), StringComparison.Ordinal);

    public static BillingStatement Create(Guid accountId, BillingRange days, byte[] content, string actor, DateTimeOffset now)
    {
        return new BillingStatement
        {
            BillingAccountId = accountId,
            StartsOn = days.Start,
            EndsOn = days.End,
            Content = content,
            Checksum = InvoiceFile.Sum(content),
            CreatedAt = now,
            CreatedBy = actor
        };
    }
}
