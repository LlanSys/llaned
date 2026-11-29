using LE.Domain.Features.Intake.Batches.Contracts.Repositories;
using LE.Domain.Features.Intake.Batches.Entities;
using LE.Persistence.Common.Repositories;
using LE.Persistence.Features.Intake.DataContext;
using Microsoft.EntityFrameworkCore;

namespace LE.Persistence.Features.Intake.Batches.Repositories;

public sealed class IntakeBatchRepository(IntakeDBContext dbContext) : Repository<IntakeBatch>(dbContext), IIntakeBatchRepository
{
    public async Task<IntakeBatch?> LoadAsync(Guid batchId, CancellationToken cancellationToken)
    {
        return await dbContext.IntakeBatches
            .FirstOrDefaultAsync(batch => batch.Id == batchId, cancellationToken)
            .ConfigureAwait(false);
    }
}
