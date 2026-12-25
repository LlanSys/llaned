namespace LE.Application.Features.ControlPlane.Billing;

/// <summary>
/// The only way to make a paid provider call. The call is saved first, then made, then completed with what it used. One
/// meter serves one scope; <see cref="Begin"/> names the work the scope's calls belong to.
/// </summary>
public interface IUsageMeter
{
    void Begin(UsageSource source);

    /// <summary>
    /// Makes the call. Throws <see cref="UsageNotRecordedException"/>, without calling the provider, when the ledger
    /// cannot be written. A failure that <paramref name="isNotCharged"/> accepts settles at zero; any other failure may
    /// have been charged, so its entry stays open and becomes Unknown.
    /// </summary>
    Task<T> MeasureAsync<T>(
        UsageCall call,
        Func<CancellationToken, Task<T>> send,
        Func<T, UsageReading> read,
        Func<Exception, bool> isNotCharged,
        CancellationToken cancellationToken);
}
