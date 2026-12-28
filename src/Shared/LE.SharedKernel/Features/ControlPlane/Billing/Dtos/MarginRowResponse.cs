namespace LE.SharedKernel.Features.ControlPlane.Billing.Dtos;

/// <summary>One client period, or a workspace that nobody is charged for. An amount is null when an exchange rate is missing.</summary>
public sealed record MarginRowResponse(
    Guid? AccountId,
    string Name,
    Guid? PeriodId,
    DateOnly StartsOn,
    DateOnly EndsOn,
    bool IsRunning,
    int Scripts,
    decimal? Income,
    decimal? Cost,
    decimal? EstimatedCost,
    decimal? SharedCost,
    decimal? Margin,
    decimal? MarginPercent,
    decimal? TargetPercent,
    bool IsBelowTarget,
    IReadOnlyList<string> Problems);
