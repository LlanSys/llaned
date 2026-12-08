namespace LE.Domain.Features.Review.Common;

/// <summary>Raised when a save would overwrite a change the user has not seen. Handlers translate it into a conflict response.</summary>
public sealed class ReviewConflictException : Exception
{
    public ReviewConflictException()
        : base("This was changed since you opened it. The latest version is shown.")
    {
    }

    public ReviewConflictException(string message)
        : base(message)
    {
    }

    public ReviewConflictException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
