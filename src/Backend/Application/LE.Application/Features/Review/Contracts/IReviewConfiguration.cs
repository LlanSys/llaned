namespace LE.Application.Features.Review.Contracts;

/// <summary>Review settings from configuration.</summary>
public interface IReviewConfiguration
{
    /// <summary>Scripts below this percentage are in the fail band when the moderation sample is drawn.</summary>
    decimal PassMarkPercent
    {
        get;
    }
}
