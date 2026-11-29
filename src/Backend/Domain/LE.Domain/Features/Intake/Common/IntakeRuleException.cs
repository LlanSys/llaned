namespace LE.Domain.Features.Intake.Common;

/// <summary>Raised when an intake invariant is broken. Handlers translate it into a business-rule response.</summary>
public sealed class IntakeRuleException : Exception
{
    public IntakeRuleException()
    {
    }

    public IntakeRuleException(string message)
        : base(message)
    {
    }

    public IntakeRuleException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
