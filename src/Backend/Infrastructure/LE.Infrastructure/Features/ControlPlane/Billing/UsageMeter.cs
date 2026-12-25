using LE.Application.Features.ControlPlane.Billing;
using Microsoft.Extensions.Logging;

namespace LE.Infrastructure.Features.ControlPlane.Billing;

internal sealed partial class UsageMeter(IUsageRecorder recorder, ILogger<UsageMeter> logger) : IUsageMeter
{
    private UsageSource? _source;
    private int _sequence;

    public void Begin(UsageSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        _source = source;
        _sequence = 0;
    }

    public async Task<T> MeasureAsync<T>(
        UsageCall call,
        Func<CancellationToken, Task<T>> send,
        Func<T, UsageReading> read,
        Func<Exception, bool> isNotCharged,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(call);
        ArgumentNullException.ThrowIfNull(send);
        ArgumentNullException.ThrowIfNull(read);
        ArgumentNullException.ThrowIfNull(isNotCharged);
        var source = _source ?? throw new InvalidOperationException("Name the work with Begin before making a paid call.");
        Guid entryId;

        try
        {
            entryId = await recorder.StartAsync(source, Interlocked.Increment(ref _sequence), call, cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            throw new UsageNotRecordedException("The usage ledger could not record the call, so it was not made.", exception);
        }

        T result;

        try
        {
            result = await send(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception exception) when (isNotCharged(exception))
        {
            await SettleAsync(entryId, UsageReading.NotCharged).ConfigureAwait(false);
            throw;
        }

        await SettleAsync(entryId, read(result)).ConfigureAwait(false);
        return result;
    }

    /// <summary>
    /// The provider has already answered, so neither a stopping host nor a ledger fault may lose the answer. An entry that
    /// cannot be completed becomes Unknown later; its real quantities are in the log.
    /// </summary>
    private async Task SettleAsync(Guid entryId, UsageReading reading)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));

        try
        {
            await recorder.SettleAsync(entryId, reading, timeout.Token).ConfigureAwait(false);
        }
        catch (Exception exception)
        {
            LogNotSettled(logger, entryId, reading.Input, reading.Output, reading.RequestId, exception);
        }
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "Usage entry {EntryId} could not be completed: {Input} in, {Output} out, provider request {RequestId}.")]
    private static partial void LogNotSettled(ILogger logger, Guid entryId, long input, long output, string? requestId, Exception exception);
}
