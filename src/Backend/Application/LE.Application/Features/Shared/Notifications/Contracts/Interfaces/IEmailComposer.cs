using LE.SharedKernel.Features.Shared.Notifications.Dtos;
using LE.Application.Features.IAM.Users.IntegrationEvents;
using LE.Domain.Features.IAM.Users.Events;
using LE.Domain.Shared.Contracts.Common;
using LE.Domain.Shared.Entities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Shared.EmailTemplates.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace LE.Application.Features.Shared.Notifications.Contracts.Interfaces;

public interface IEmailComposer<TEvent> where TEvent : IIntegrationEvent
{
    Task<AppResponse<ComposeEmailResponse>> ComposeAsync(TEvent evt, CancellationToken ct);
    Task<EmailTemplate?> ResolveTemplateAsync(EmailTemplateType emailTemplateType, CancellationToken cancellationToken);

}
