namespace LE.Domain.Features.Assessment.Common;

/// <summary>Raised when an assessment invariant is broken. Handlers translate it into a business-rule response.</summary>
public sealed class AssessmentRuleException : Exception
{
    public AssessmentRuleException()
    {
    }

    public AssessmentRuleException(string message)
        : base(message)
    {
    }

    public AssessmentRuleException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
