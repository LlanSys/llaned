namespace LE.Domain.Features.Review.Common;

/// <summary>Raised when a review invariant is broken. Handlers translate it into a business-rule response.</summary>
public sealed class ReviewRuleException : Exception
{
    public ReviewRuleException()
    {
    }

    public ReviewRuleException(string message)
        : base(message)
    {
    }

    public ReviewRuleException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
