using LE.Application.Features.Review.Contracts;
using LE.Infrastructure.Configuration;
using Microsoft.Extensions.Options;

namespace LE.Infrastructure.Features.Review;

/// <summary>Exposes the Review section to the application layer.</summary>
internal sealed class ReviewConfiguration(IOptions<ReviewSettings> options) : IReviewConfiguration
{
    public decimal PassMarkPercent => options.Value.PassMarkPercent;
}
