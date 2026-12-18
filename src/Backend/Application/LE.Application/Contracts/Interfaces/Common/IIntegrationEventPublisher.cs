using LE.Domain.Features.IAM.Contracts;
using LE.Domain.Shared.Contracts;
using LE.Domain.Shared.Contracts.Common;

namespace LE.Application.Contracts.Interfaces.Common;

public interface IIntegrationEventPublisher
{
    /// <summary>False when messaging is switched off and staged events go nowhere.</summary>
    bool IsDurable { get; }

    Task PublishAsync<TIntegrationEvent>(TIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
        where TIntegrationEvent : IIntegrationEvent;
}
