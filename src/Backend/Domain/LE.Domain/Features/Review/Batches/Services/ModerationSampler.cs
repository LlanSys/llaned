using LE.Domain.Features.Review.Scripts.Entities;

namespace LE.Domain.Features.Review.Batches.Services;

/// <summary>
/// Draws the scripts a moderator checks: 10% of the batch, at least five, or all of a smaller batch. Scripts are picked
/// at random in turn from the fail, lower, middle and upper bands of marks, so every band is seen.
/// </summary>
public static class ModerationSampler
{
    public const int MinimumSize = 5;
    private const decimal Share = 0.1m;
    private const int Bands = 4;

    public static int SizeFor(int scripts)
    {
        return Math.Min(scripts, Math.Max(MinimumSize, (int)Math.Ceiling(scripts * Share)));
    }

    /// <param name="scripts">The scripts to draw from.</param>
    /// <param name="required">Scripts that must be in the sample, such as those queried last time.</param>
    /// <param name="passMarkPercent">Scripts below this percentage are in the fail band.</param>
    /// <param name="pick">Returns a random index below the number it is given.</param>
    public static IReadOnlyList<Guid> Draw(
        IReadOnlyCollection<ScriptReview> scripts,
        IReadOnlyCollection<Guid> required,
        decimal passMarkPercent,
        Func<int, int> pick)
    {
        ArgumentNullException.ThrowIfNull(scripts);
        ArgumentNullException.ThrowIfNull(required);
        ArgumentNullException.ThrowIfNull(pick);

        var size = SizeFor(scripts.Count);
        var sample = scripts.Where(script => required.Contains(script.Id)).Select(script => script.Id).ToList();
        var remaining = scripts.Where(script => !required.Contains(script.Id)).ToLookup(script => BandOf(script.Percent, passMarkPercent), script => script.Id);
        var bands = Enumerable.Range(0, Bands).Select(band => remaining[band].ToList()).ToList();

        for (var turn = 0; sample.Count < size; turn++)
        {
            var band = bands[turn % Bands];

            if (band.Count > 0)
            {
                var index = pick(band.Count);
                sample.Add(band[index]);
                band.RemoveAt(index);
            }
        }

        return sample;
    }

    /// <summary>0 fail, then the passing range split in three: 1 lower, 2 middle, 3 upper.</summary>
    public static int BandOf(decimal percent, decimal passMarkPercent)
    {
        if (percent < passMarkPercent)
        {
            return 0;
        }

        var third = (100m - passMarkPercent) / 3m;
        return percent < passMarkPercent + third ? 1 : percent < passMarkPercent + (2m * third) ? 2 : 3;
    }
}
