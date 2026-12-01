namespace LE.Domain.Features.Grading.Common;

/// <summary>Raised when a grading invariant is broken. Handlers translate it into a business-rule response.</summary>
public sealed class GradingRuleException : Exception
{
    public GradingRuleException()
    {
    }

    public GradingRuleException(string message)
        : base(message)
    {
    }

    public GradingRuleException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
