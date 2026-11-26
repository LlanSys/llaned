using LE.Domain.Features.Shared.EmailTemplates.Entities;
using LE.Domain.Shared.Contracts.Repositories;
using System;
using System.Collections.Generic;
using System.Text;

namespace LE.Domain.Features.Shared.EmailTemplates.Contracts.Repositories;

public interface IEmailTemplateRepository : IRepository<EmailTemplate>
{
}
