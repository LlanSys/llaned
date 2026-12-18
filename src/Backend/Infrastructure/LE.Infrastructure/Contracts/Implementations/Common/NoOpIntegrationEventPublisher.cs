using LE.Application.Contracts.Interfaces.Common;
using LE.Domain.Shared.Contracts.Common;

namespace LE.Infrastructure.Contracts.Implementations.Common;

internal sealed class NoOpIntegrationEventPublisher : IIntegrationEventPublisher
{
    public bool IsDurable => false;

    public Task PublishAsync<TIntegrationEvent>(
        TIntegrationEvent integrationEvent,
        CancellationToken cancellationToken = default)
        where TIntegrationEvent : IIntegrationEvent
        => Task.CompletedTask;
}
