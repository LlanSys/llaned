namespace LE.Domain.Features.Reporting.Common;

/// <summary>Raised when a save would overwrite a change the user has not seen. Handlers translate it into a conflict response.</summary>
public sealed class ReportingConflictException : Exception
{
    public ReportingConflictException()
        : base("This was changed since you opened it. The latest version is shown.")
    {
    }

    public ReportingConflictException(string message)
        : base(message)
    {
    }

    public ReportingConflictException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
