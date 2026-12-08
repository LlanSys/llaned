using System.Security.Cryptography;
using LE.Application.Features.Review.Contracts;

namespace LE.Infrastructure.Features.Review;

/// <summary>Unpredictable numbers, so nobody can guess which scripts a moderator will be given.</summary>
internal sealed class ReviewRandom : IReviewRandom
{
    public int Next(int maxExclusive)
    {
        return RandomNumberGenerator.GetInt32(maxExclusive);
    }
}
