namespace LE.Application.Features.Review.Contracts;

/// <summary>Where the moderation sample gets its randomness, so tests can fix it.</summary>
public interface IReviewRandom
{
    /// <summary>A random number from 0 up to, but not including, <paramref name="maxExclusive"/>.</summary>
    int Next(int maxExclusive);
}
