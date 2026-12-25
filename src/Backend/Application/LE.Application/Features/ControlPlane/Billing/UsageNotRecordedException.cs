namespace LE.Application.Features.ControlPlane.Billing;

/// <summary>The ledger could not save a paid call, so the call was not made. The work can be tried again later.</summary>
public sealed class UsageNotRecordedException : Exception
{
    public UsageNotRecordedException()
        : this("The usage ledger could not record the call, so it was not made.")
    {
    }

    public UsageNotRecordedException(string message)
        : base(message)
    {
    }

    public UsageNotRecordedException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
