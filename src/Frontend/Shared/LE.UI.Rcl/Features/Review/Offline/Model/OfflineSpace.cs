namespace LE.UI.Rcl.Features.Review.Offline.Model;

/// <summary>Whether a batch fits in the browser's storage before its page images download.</summary>
public static class OfflineSpace
{
    /// <summary>A scanned page is usually well under this; the estimate errs on the large side.</summary>
    public const long BytesPerPage = 750_000;

    /// <summary>Scripts, answers and the queue of changes, per script.</summary>
    public const long BytesPerScript = 60_000;

    public static long Estimate(int scripts, int pages)
    {
        return (scripts * BytesPerScript) + (pages * BytesPerPage);
    }

    /// <summary>True when the browser reports enough free space, or reports nothing to go on.</summary>
    public static bool Fits(long needed, long usage, long quota)
    {
        return quota <= 0 || quota - usage >= needed;
    }

    public static string Megabytes(long bytes)
    {
        return $"{Math.Max(1, (long)Math.Ceiling(bytes / 1_000_000d))} MB";
    }
}
