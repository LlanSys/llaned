namespace LE.UI.Rcl.Features.Review.Offline.Model;

/// <summary>The offline PIN: 6 to 32 digits. It protects the copies on the device; five wrong PINs wipe them.</summary>
public static class OfflinePin
{
    public const int MinLength = 6;
    public const int MaxLength = 32;

    /// <summary>Why the PIN cannot be used, or null when it can.</summary>
    public static string? Check(string? pin, string? confirm)
    {
        if (string.IsNullOrEmpty(pin) || pin.Length < MinLength || pin.Length > MaxLength || !pin.All(char.IsAsciiDigit))
        {
            return $"Use {MinLength} or more digits.";
        }

        return string.Equals(pin, confirm, StringComparison.Ordinal) ? null : "The two PINs do not match.";
    }
}
