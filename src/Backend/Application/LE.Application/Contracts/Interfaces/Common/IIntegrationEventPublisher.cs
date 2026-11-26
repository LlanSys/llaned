using LE.Domain.Features.IAM.Contracts;
using LE.Domain.Shared.Contracts;
using LE.Domain.Shared.Contracts.Common;

namespace LE.Application.Contracts.Interfaces.Common;

public interface IIntegrationEventPublisher
{
    Task PublishAsync<TIntegrationEvent>(TIntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
        where TIntegrationEvent : IIntegrationEvent;
}
