using LE.Domain.Shared.Contracts.Common;
using LE.Domain.Shared.Contracts;
using LE.Domain.Shared.Contracts.Repositories;
using LE.Domain.Features.Shared.EmailTemplates.Contracts.Repositories;
using LE.Domain.Features.Shared.FailedMessages.Contracts.Repositories;

using LE.Domain.Features.Shared.Payments.Contracts.Repositories;
using LE.Domain.Features.Shared.OrgSettings.Contracts.Repositories;

namespace LE.Domain.Features.Shared.Contracts;

public interface ISharedUnitOfWork : ITransactionalUnitOfWork
{

    IEmailTemplateRepository EmailTemplateRepository { get; }
    IFailedMessageRepository FailedMessageRepository { get; }
    IPaymentRecordRepository PaymentRecordRepository { get; }
    IOrgSettingRepository OrgSettingRepository { get; }

    Task<int> CompleteWithEventsAsync(List<IIntegrationEvent>? appEvents = null, CancellationToken ct = default);
}
