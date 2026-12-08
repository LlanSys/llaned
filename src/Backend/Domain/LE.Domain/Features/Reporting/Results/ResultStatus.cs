namespace LE.Domain.Features.Reporting.Results;

public enum ResultStatus
{
    Pass = 1,
    Fail = 2,

    /// <summary>A mark the total needs is not there. Never treated as zero.</summary>
    Missing = 3,

    /// <summary>The marks contradict each other, so a person has to sort them out.</summary>
    Unclear = 4
}
