using LE.SharedKernel.Features.Shared.Notifications.Dtos;
using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.IAM.Users.Contracts.Interfaces;
using LE.Application.Features.Shared.Notifications.Contracts.Interfaces;
using LE.SharedKernel.Extensions;
using LE.Application.Features.IAM.Users.IntegrationEvents;
using LE.Application.Features.IAM.Users.Mappings;
using LE.Application.Features.Shared.EmailTemplates.Mappings;
using LE.Domain.Features.IAM.Contracts;
using LE.Domain.Shared.Contracts;
using LE.Domain.Shared.Contracts.Common;
using LE.Domain.Shared.Entities;
using LE.Domain.Features.Shared.FailedMessages.Enums;

using LE.Infrastructure.Logging;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Shared.EmailTemplates.Enums;
using MassTransit;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Text.Json;

namespace LE.Infrastructure.Messaging.Consumers;

public abstract class IntegrationEventEmailConsumer<TEvent>(
    IEmailComposer<TEvent> composer,
    ISharedUnitOfWork sharedUnitOfWork,
    ILogger<IntegrationEventEmailConsumer<TEvent>> logger, TimeProvider timeProvider) : IConsumer<TEvent> where TEvent : class, IIntegrationEvent

{
    public async Task Consume(ConsumeContext<TEvent> context)
    {
        ArgumentNullException.ThrowIfNull(context, nameof(context));

        var evt = context.Message;
        var retryAttempt = context.GetRetryAttempt();
        var messageId = context.MessageId?.ToString() ?? Guid.CreateVersion7().ToString();

        try
        {
            var composed = await composer.ComposeAsync(evt, context.CancellationToken).ConfigureAwait(false);
            if (!composed.IsSuccess || composed.Data is null)
            {
                MessageBusLogDefinitions.LogEmailCompositionFailed(logger, messageId);
                return;
            }

            await context.Publish(new SendEmailRequest
            {
                To = composed.Data.RecipientEmail,
                Subject = composed.Data.Subject,
                Body = composed.Data.Body

            }, context.CancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (MessageRetryPolicy.IsFinalAttempt(context))
        {
            MessageBusLogDefinitions.LogPermanentEventFailure(logger, typeof(TEvent).Name, retryAttempt + 1, ex);

            var failed = FailedMessage.RecordPermanentFailure(
                timeProvider.GetUtcNow(),
                messageId,
                typeof(TEvent).FullName!,
                JsonSerializer.Serialize(evt),
                ex.Message,
                retryAttempt,
                GetType().Name,
                messageId,
                ex.StackTrace);

            await sharedUnitOfWork.FailedMessageRepository.CreateAsync(failed, context.CancellationToken).ConfigureAwait(false);
            await sharedUnitOfWork.CompleteAsync(context.CancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            MessageBusLogDefinitions.LogTransientEventFailure(logger, typeof(TEvent).Name, retryAttempt + 1, ex);
            throw; // let MassTransit retry
        }
    }
}
