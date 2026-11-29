using LE.Domain.Features.Intake.Scripts.Contracts.Repositories;
using LE.Domain.Features.Intake.Scripts.Entities;
using LE.Persistence.Common.Repositories;
using LE.Persistence.Features.Intake.DataContext;
using Microsoft.EntityFrameworkCore;

namespace LE.Persistence.Features.Intake.Scripts.Repositories;

public sealed class ScriptRepository(IntakeDBContext dbContext) : Repository<Script>(dbContext), IScriptRepository
{
    public async Task<Script?> LoadAsync(Guid scriptId, CancellationToken cancellationToken)
    {
        return await dbContext.Scripts
            .Include(script => script.Pages)
            .Include(script => script.Answers)
            .Include(script => script.Exceptions)
            .AsSplitQuery()
            .FirstOrDefaultAsync(script => script.Id == scriptId, cancellationToken)
            .ConfigureAwait(false);
    }
}
