using LE.Domain.Shared.Contracts.Repositories;
using LE.Domain.Features.Shared.Payments.Entities;

namespace LE.Domain.Features.Shared.Payments.Contracts.Repositories;

public interface IPaymentRecordRepository : IRepository<PaymentRecord>;
