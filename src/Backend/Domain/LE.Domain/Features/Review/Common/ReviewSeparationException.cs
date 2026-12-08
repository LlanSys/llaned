namespace LE.Domain.Features.Review.Common;

/// <summary>Raised when someone who helped mark a batch tries to moderate it. Handlers translate it into a forbidden response.</summary>
public sealed class ReviewSeparationException : Exception
{
    public ReviewSeparationException()
        : base("You helped mark this batch, so someone else must moderate it.")
    {
    }

    public ReviewSeparationException(string message)
        : base(message)
    {
    }

    public ReviewSeparationException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
