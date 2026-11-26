using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.IAM.Users.IntegrationEvents;
using LE.Application.Utilities;
using LE.Domain.Features.IAM.Users.Events;
using MediatR;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Text;

namespace LE.Application.Features.IAM.Users.EventHandlers;

internal sealed class AppUserCreatedEventHandler(IIntegrationEventPublisher integrationEventPublisher, ILogger<AppUserCreatedEventHandler> logger)
    : INotificationHandler<AppUserCreatedEvent>
{
    public async Task Handle(AppUserCreatedEvent evt, CancellationToken cancellationToken)
    {
        try
        {
            ArgumentNullException.ThrowIfNull(evt);

            var integrationEvent = new AppUserCreatedIntegrationEvent(
                evt.UserId,
                evt.TenantId,
                evt.UserName,
                evt.FullName,
                evt.Email,
                evt.OccurredAt);

            await integrationEventPublisher.PublishAsync(integrationEvent, cancellationToken).ConfigureAwait(false);

            LogDefinitions.LogAppUserCreatedIntegrationStaged(logger, evt.UserId);

        }
        catch (Exception ex)
        {
            LogDefinitions.LogAppUserCreatedIntegrationPublishFailed(logger, evt?.UserId ?? string.Empty, ex);
            throw;
        }
    }
}
