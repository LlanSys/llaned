using LE.Domain.Features.Grading.Scripts.Contracts.Repositories;
using LE.Domain.Features.Grading.Scripts.Entities;
using LE.Persistence.Common.Repositories;
using LE.Persistence.Features.Grading.DataContext;
using Microsoft.EntityFrameworkCore;

namespace LE.Persistence.Features.Grading.Scripts.Repositories;

public sealed class ScriptGradeRepository(GradingDBContext dbContext) : Repository<ScriptGrade>(dbContext), IScriptGradeRepository
{
    public async Task<ScriptGrade?> LoadAsync(Guid scriptGradeId, CancellationToken cancellationToken)
    {
        return await dbContext.ScriptGrades
            .Include(grade => grade.Answers)
            .ThenInclude(answer => answer.Criteria)
            .AsSplitQuery()
            .FirstOrDefaultAsync(grade => grade.Id == scriptGradeId, cancellationToken)
            .ConfigureAwait(false);
    }
}
