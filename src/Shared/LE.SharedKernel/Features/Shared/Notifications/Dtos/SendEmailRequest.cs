using MediatR;
using LE.SharedKernel.Dtos.Common;
using System;
using System.Collections.Generic;
using System.Text;

namespace LE.SharedKernel.Features.Shared.Notifications.Dtos;

public record SendEmailRequest : IRequest<AppResponse<SendEmailResponse>>
{
    public string? To
    {
        get; set;
    }
    public string? Subject
    {
        get; set;
    }
    public string? Body
    {
        get; set;
    }

    /// <summary>Files sent with the email. Keep them small: providers refuse messages above about 10 MB.</summary>
    public IReadOnlyList<EmailAttachment> Attachments { get; set; } = [];
}
