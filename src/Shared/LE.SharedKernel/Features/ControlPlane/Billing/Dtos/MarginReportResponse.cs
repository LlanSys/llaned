namespace LE.SharedKernel.Features.ControlPlane.Billing.Dtos;

public sealed record MarginReportResponse(
    DateOnly Month,
    string Currency,
    IReadOnlyList<MarginRowResponse> Rows,
    int Total,
    int Page,
    int PageSize,
    int Scripts,
    decimal? SharedCosts,
    decimal? SharedCostPerScript,
    IReadOnlyList<ProviderBillCheckResponse> Bills,
    decimal BillTolerancePercent,
    IReadOnlyList<MonthlyCostResponse> MonthlyCosts,
    IReadOnlyList<string> Providers,
    IReadOnlyList<string> Problems);
