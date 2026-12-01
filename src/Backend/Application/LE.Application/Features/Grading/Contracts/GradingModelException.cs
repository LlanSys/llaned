namespace LE.Application.Features.Grading.Contracts;

/// <summary>A provider call failed. The message is safe to show to staff; vendor details stay in the inner exception.</summary>
public sealed class GradingModelException : Exception
{
    public GradingModelException()
    {
    }

    public GradingModelException(string message)
        : base(message)
    {
    }

    public GradingModelException(string message, Exception innerException)
        : base(message, innerException)
    {
    }

    public GradingModelException(GradingFailureKind kind, string message, Exception? innerException = null)
        : base(message, innerException)
    {
        Kind = kind;
    }

    public GradingFailureKind Kind
    {
        get;
    } = GradingFailureKind.Transient;
}
