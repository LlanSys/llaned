using LE.Domain.Features.IAM.Users.Contracts.Repositories;
using LE.Domain.Shared.Contracts.Repositories;
using LE.Domain.Shared.Entities;
using LE.Persistence.Common.Repositories;
using LE.Persistence.Features.Shared.DataContext;

namespace LE.Persistence.Features.Shared.EmailTemplates.Repositories;

internal sealed class SharedEmailTemplateRepository(SharedDBContext context) : Repository<EmailTemplate>(context), IEmailTemplateRepository { }
