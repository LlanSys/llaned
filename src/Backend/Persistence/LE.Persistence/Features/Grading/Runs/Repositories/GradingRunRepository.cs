using LE.Domain.Features.Grading.Runs.Contracts.Repositories;
using LE.Domain.Features.Grading.Runs.Entities;
using LE.Persistence.Common.Repositories;
using LE.Persistence.Features.Grading.DataContext;
using Microsoft.EntityFrameworkCore;

namespace LE.Persistence.Features.Grading.Runs.Repositories;

public sealed class GradingRunRepository(GradingDBContext dbContext) : Repository<GradingRun>(dbContext), IGradingRunRepository
{
    public async Task<GradingRun?> LoadAsync(Guid runId, CancellationToken cancellationToken)
    {
        return await dbContext.GradingRuns
            .FirstOrDefaultAsync(run => run.Id == runId, cancellationToken)
            .ConfigureAwait(false);
    }
}
