namespace LE.Domain.Features.Reporting.Common;

/// <summary>Raised when a reporting rule is broken. Handlers translate it into a business-rule response.</summary>
public sealed class ReportingRuleException : Exception
{
    public ReportingRuleException()
    {
    }

    public ReportingRuleException(string message)
        : base(message)
    {
    }

    public ReportingRuleException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
