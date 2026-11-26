using LE.SharedKernel.Features.Shared.Notifications.Dtos;
using LE.SharedKernel.Dtos.Common;
using System;
using System.Collections.Generic;
using System.Text;

namespace LE.Application.Features.Shared.Notifications.Contracts.Interfaces;

public interface IEmailService
{
    Task<AppResponse<SendEmailResponse>> SendEmailAsync(SendEmailRequest sendEmailRequest, CancellationToken cancellationToken);
}
