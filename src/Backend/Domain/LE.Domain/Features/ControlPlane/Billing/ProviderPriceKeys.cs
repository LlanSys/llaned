namespace LE.Domain.Features.ControlPlane.Billing;

/// <summary>
/// The stored form of a price's provider and model: trimmed and lowercase, with a Bedrock version suffix (":0") dropped.
/// </summary>
public static class ProviderPriceKeys
{
    private static readonly string[] GeographicPrefixes = ["us.", "eu.", "apac.", "jp.", "au."];

    public static string Normalize(string key)
    {
        ArgumentNullException.ThrowIfNull(key);
        return key.Trim().ToLowerInvariant();
    }

    public static string NormalizeModel(string model)
    {
        return Normalize(model).Split(':')[0];
    }

    /// <summary>
    /// The model keys to try, best first. A geographic routing prefix falls back to the plain model, which is priced the
    /// same. "global." does not: AWS prices global routing separately, so it needs its own price.
    /// </summary>
    public static IReadOnlyList<string> Candidates(string model)
    {
        var key = NormalizeModel(model);
        var prefix = GeographicPrefixes.FirstOrDefault(prefix => key.StartsWith(prefix, StringComparison.Ordinal));
        return prefix is null ? [key] : [key, key[prefix.Length..]];
    }
}
