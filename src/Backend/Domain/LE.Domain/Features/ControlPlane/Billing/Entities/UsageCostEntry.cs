using LE.Domain.Features.ControlPlane.Billing.Enums;

namespace LE.Domain.Features.ControlPlane.Billing.Entities;

/// <summary>
/// What LlanSys pays for one provider call. The entry is saved before the call and completed once; after that it never
/// changes: a wrong cost is put right by adding entries (<see cref="Correct"/>). The price is copied from <see cref="ProviderPrice"/> when the call starts, so later price changes do not
/// alter it. It holds identifiers and quantities only, never names, answers or prompts.
/// </summary>
public sealed class UsageCostEntry
{
    public const int RequestIdMaxLength = 256;

    private UsageCostEntry()
    {
    }

    public Guid Id { get; private set; } = Guid.CreateVersion7();

    public Guid TenantId
    {
        get; private set;
    }

    public string SourceType { get; private set; } = string.Empty;

    public Guid SourceId
    {
        get; private set;
    }

    /// <summary>Unique for each call, so one call is never recorded twice.</summary>
    public string IdempotencyKey { get; private set; } = string.Empty;

    public string Provider { get; private set; } = string.Empty;

    public string Model { get; private set; } = string.Empty;

    public string Unit { get; private set; } = string.Empty;

    public long EstimatedInput
    {
        get; private set;
    }

    public long EstimatedOutput
    {
        get; private set;
    }

    public long InputQuantity
    {
        get; private set;
    }

    public long OutputQuantity
    {
        get; private set;
    }

    /// <summary>The price that applied, or null when the model had none. Such a call has no cost and needs a price.</summary>
    public Guid? ProviderPriceId
    {
        get; private set;
    }

    public decimal? InputPrice
    {
        get; private set;
    }

    public decimal? OutputPrice
    {
        get; private set;
    }

    public int? PricePerQuantity
    {
        get; private set;
    }

    public string? Currency
    {
        get; private set;
    }

    /// <summary>Null while the call runs, and for a call whose model has no price. Never zero for want of a price.</summary>
    public decimal? Cost
    {
        get; private set;
    }

    public UsageCostState State
    {
        get; private set;
    }

    public UsageCostKind Kind
    {
        get; private set;
    } = UsageCostKind.Call;

    /// <summary>The entry that a reversal or correction puts right. An entry is corrected at most once; a second mistake corrects the correction.</summary>
    public Guid? CorrectsEntryId
    {
        get; private set;
    }

    /// <summary>Copied from a grade made before its calls were recorded. Its cost is the estimate stored on the grade.</summary>
    public bool IsHistorical
    {
        get; private set;
    }

    public string? RequestId
    {
        get; private set;
    }

    public DateTimeOffset OccurredAt
    {
        get; private set;
    }

    public DateTimeOffset? CompletedAt
    {
        get; private set;
    }

    public static UsageCostEntry Start(
        Guid tenantId,
        string sourceType,
        Guid sourceId,
        string idempotencyKey,
        string provider,
        string model,
        string unit,
        long estimatedInput,
        long estimatedOutput,
        ProviderPrice? price,
        DateTimeOffset now)
    {
        var entry = Create(tenantId, sourceType, sourceId, idempotencyKey, provider, model, unit, now);
        entry.EstimatedInput = Math.Max(0, estimatedInput);
        entry.EstimatedOutput = Math.Max(0, estimatedOutput);
        entry.ProviderPriceId = price?.Id;
        entry.InputPrice = price?.InputPrice;
        entry.OutputPrice = price?.OutputPrice;
        entry.PricePerQuantity = price?.PerQuantity;
        entry.Currency = price?.Currency;
        entry.State = UsageCostState.Started;
        return entry;
    }

    /// <summary>Records a grade's stored totals when the calls behind it were never recorded one by one.</summary>
    public static UsageCostEntry Import(
        Guid tenantId,
        string sourceType,
        Guid sourceId,
        string provider,
        string model,
        long inputTokens,
        long outputTokens,
        decimal estimatedCostUsd,
        DateTimeOffset occurredAt,
        DateTimeOffset now)
    {
        var entry = Create(tenantId, sourceType, sourceId, $"import:{sourceType}:{sourceId:N}", provider, model, UsageUnits.Token, occurredAt);
        entry.InputQuantity = Math.Max(0, inputTokens);
        entry.OutputQuantity = Math.Max(0, outputTokens);
        entry.Cost = estimatedCostUsd;
        entry.Currency = "USD";
        entry.State = UsageCostState.Settled;
        entry.IsHistorical = true;
        entry.CompletedAt = now;
        return entry;
    }

    /// <summary>The call ended. Zero quantities mean the provider refused it without charging.</summary>
    public void Settle(long input, long output, string? requestId, DateTimeOffset now)
    {
        EnsureStarted();
        InputQuantity = Math.Max(0, input);
        OutputQuantity = Math.Max(0, output);
        RequestId = requestId is { Length: > RequestIdMaxLength } ? requestId[..RequestIdMaxLength] : requestId;
        Cost = CostOf(InputQuantity, OutputQuantity);
        State = UsageCostState.Settled;
        CompletedAt = now;
    }

    /// <summary>No result ever arrived. The quantities stay zero and the cost is an estimate.</summary>
    public void MarkUnknown(DateTimeOffset now)
    {
        EnsureStarted();
        Cost = CostOf(EstimatedInput, EstimatedOutput);
        State = UsageCostState.Unknown;
        CompletedAt = now;
    }

    /// <summary>
    /// The entries that replace this one's cost: one takes the old cost away, unless there was none, and one adds the right
    /// cost. Both keep the time of the call, so the cost stays in the period it belongs to.
    /// </summary>
    public IReadOnlyList<UsageCostEntry> Correct(decimal cost, string currency, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(currency);
        ArgumentOutOfRangeException.ThrowIfNegative(cost);

        if (State == UsageCostState.Started || Kind == UsageCostKind.Reversal)
        {
            throw new InvalidOperationException("Only a finished call or an earlier correction can be corrected.");
        }

        var correction = Copy(UsageCostKind.Correction, now);
        correction.Cost = cost;
        correction.Currency = currency;
        correction.State = UsageCostState.Settled;

        if (Cost is null)
        {
            return [correction];
        }

        var reversal = Copy(UsageCostKind.Reversal, now);
        reversal.Cost = -Cost;
        reversal.Currency = Currency;
        reversal.State = State;
        return [reversal, correction];
    }

    private UsageCostEntry Copy(UsageCostKind kind, DateTimeOffset now)
    {
        var entry = Create(TenantId, SourceType, SourceId, $"{(kind == UsageCostKind.Reversal ? "reversal" : "correction")}:{Id:N}", Provider, Model, Unit, OccurredAt);
        entry.Kind = kind;
        entry.CorrectsEntryId = Id;
        entry.IsHistorical = IsHistorical;
        entry.CompletedAt = now;
        return entry;
    }

    private static UsageCostEntry Create(
        Guid tenantId,
        string sourceType,
        Guid sourceId,
        string idempotencyKey,
        string provider,
        string model,
        string unit,
        DateTimeOffset occurredAt)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceType);
        ArgumentException.ThrowIfNullOrWhiteSpace(idempotencyKey);
        ArgumentException.ThrowIfNullOrWhiteSpace(provider);
        ArgumentException.ThrowIfNullOrWhiteSpace(model);
        ArgumentException.ThrowIfNullOrWhiteSpace(unit);

        if (tenantId == Guid.Empty || sourceId == Guid.Empty)
        {
            throw new ArgumentException("A paid call needs its workspace and the record that caused it.");
        }

        return new UsageCostEntry
        {
            TenantId = tenantId,
            SourceType = sourceType,
            SourceId = sourceId,
            IdempotencyKey = idempotencyKey,
            Provider = ProviderPriceKeys.Normalize(provider),
            Model = model.Trim(),
            Unit = unit,
            OccurredAt = occurredAt
        };
    }

    private decimal? CostOf(long input, long output)
    {
        return PricePerQuantity is { } per
            ? Math.Round(((input * (InputPrice ?? 0m)) + (output * (OutputPrice ?? 0m))) / per, 8, MidpointRounding.AwayFromZero)
            : null;
    }

    private void EnsureStarted()
    {
        if (State != UsageCostState.Started)
        {
            throw new InvalidOperationException($"The usage entry is already {State}.");
        }
    }
}
