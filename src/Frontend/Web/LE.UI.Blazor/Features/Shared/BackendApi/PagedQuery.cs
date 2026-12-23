using System.Globalization;

namespace LE.UI.Blazor.Features.Shared.BackendApi;

/// <summary>Builds the query string of a list endpoint paged by number. Filters without a value are left out.</summary>
internal static class PagedQuery
{
    public static string For(int page, int pageSize, params ReadOnlySpan<(string Key, string? Value)> filters)
    {
        var query = string.Create(CultureInfo.InvariantCulture, $"?page={page}&pageSize={pageSize}");

        foreach (var (key, value) in filters)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                query += $"&{key}={Uri.EscapeDataString(value)}";
            }
        }

        return query;
    }
}
