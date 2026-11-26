using LE.Domain.Features.Shared.Payments.Contracts.Repositories;
using LE.Domain.Features.Shared.Payments.Entities;
using LE.Persistence.Common.Repositories;
using LE.Persistence.Features.Shared.DataContext;

namespace LE.Persistence.Features.Shared.Payments.Repositories;

internal sealed class SharedPaymentRecordRepository(SharedDBContext context) : Repository<PaymentRecord>(context), IPaymentRecordRepository;
