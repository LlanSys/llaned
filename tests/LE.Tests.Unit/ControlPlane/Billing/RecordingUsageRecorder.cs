using LE.Application.Features.ControlPlane.Billing;

namespace LE.Tests.Unit.ControlPlane.Billing;

/// <summary>Keeps what would be saved. Failures can be switched on for starting or for completing a call.</summary>
internal sealed class RecordingUsageRecorder : IUsageRecorder
{
    public List<RecordedCall> Calls { get; } = [];

    public bool FailStart
    {
        get; set;
    }

    public bool FailSettle
    {
        get; set;
    }

    public Task<Guid> StartAsync(UsageSource source, int sequence, UsageCall call, CancellationToken cancellationToken)
    {
        if (FailStart)
        {
            throw new InvalidOperationException("The database is down.");
        }

        var recorded = new RecordedCall(Guid.CreateVersion7(), source, sequence, call);
        Calls.Add(recorded);
        return Task.FromResult(recorded.Id);
    }

    public Task SettleAsync(Guid entryId, UsageReading reading, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (FailSettle)
        {
            throw new InvalidOperationException("The database is down.");
        }

        Calls.Single(call => call.Id == entryId).Reading = reading;
        return Task.CompletedTask;
    }

    public Task<int> MarkUnansweredAsync(CancellationToken cancellationToken)
    {
        return Task.FromResult(0);
    }

    public Task<int> CountScriptsAsync(Guid tenantId, IReadOnlyCollection<GradedScript> scripts, CancellationToken cancellationToken)
    {
        return Task.FromResult(0);
    }

    public Task<int> ImportGradingCostsAsync(Guid tenantId, IReadOnlyCollection<PastGradingCost> grades, CancellationToken cancellationToken)
    {
        return Task.FromResult(0);
    }

    internal sealed record RecordedCall(Guid Id, UsageSource Source, int Sequence, UsageCall Call)
    {
        public UsageReading? Reading
        {
            get; set;
        }
    }
}
