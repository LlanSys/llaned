using System.Globalization;

namespace LE.SharedKernel.Features.Shared.Payments.Dtos;

public sealed record PaymentHistoryFilterRequest(
    Guid? Cursor = null,
    int PageSize = 20,
    string? SearchTerm = null,
    string? Provider = null,
    decimal? ExactAmount = null,
    decimal? MinAmount = null,
    decimal? MaxAmount = null,
    DateTimeOffset? StartDate = null,
    DateTimeOffset? EndDate = null,
    string? Status = null)
{
    public string BuildQueryString()
    {
        var parameters = new List<string>(10);
        Add(parameters, nameof(Cursor), Cursor?.ToString());
        Add(parameters, nameof(PageSize), PageSize.ToString(CultureInfo.InvariantCulture));
        Add(parameters, nameof(SearchTerm), SearchTerm);
        Add(parameters, nameof(Provider), Provider);
        Add(parameters, nameof(ExactAmount), ExactAmount?.ToString(CultureInfo.InvariantCulture));
        Add(parameters, nameof(MinAmount), MinAmount?.ToString(CultureInfo.InvariantCulture));
        Add(parameters, nameof(MaxAmount), MaxAmount?.ToString(CultureInfo.InvariantCulture));
        Add(parameters, nameof(StartDate), StartDate?.ToString("O", CultureInfo.InvariantCulture));
        Add(parameters, nameof(EndDate), EndDate?.ToString("O", CultureInfo.InvariantCulture));
        Add(parameters, nameof(Status), Status);

        return $"?{string.Join('&', parameters)}";
    }

    private static void Add(List<string> parameters, string key, string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return;
        }

        parameters.Add($"{Uri.EscapeDataString(key)}={Uri.EscapeDataString(value)}");
    }
}
