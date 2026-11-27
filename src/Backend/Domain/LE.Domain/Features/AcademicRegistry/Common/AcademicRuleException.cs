namespace LE.Domain.Features.AcademicRegistry.Common;

/// <summary>Raised when an academic registry invariant is broken. Handlers translate it into a business-rule response.</summary>
public sealed class AcademicRuleException : Exception
{
    public AcademicRuleException()
    {
    }

    public AcademicRuleException(string message)
        : base(message)
    {
    }

    public AcademicRuleException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
