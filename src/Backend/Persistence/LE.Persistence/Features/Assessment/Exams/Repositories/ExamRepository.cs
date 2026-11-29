using LE.Domain.Features.Assessment.Exams.Contracts.Repositories;
using LE.Domain.Features.Assessment.Exams.Entities;
using LE.Persistence.Common.Repositories;
using LE.Persistence.Features.Assessment.DataContext;
using Microsoft.EntityFrameworkCore;

namespace LE.Persistence.Features.Assessment.Exams.Repositories;

public sealed class ExamRepository(AssessmentDBContext dbContext) : Repository<Exam>(dbContext), IExamRepository
{
    public async Task<Exam?> LoadAsync(Guid examId, CancellationToken cancellationToken)
    {
        return await dbContext.Exams
            .Include(exam => exam.Sections).ThenInclude(section => section.Questions).ThenInclude(question => question.Options)
            .Include(exam => exam.Sections).ThenInclude(section => section.Questions).ThenInclude(question => question.Parts)
            .ThenInclude(part => part.Options)
            .Include(exam => exam.Schemes).ThenInclude(scheme => scheme.Answers)
            .Include(exam => exam.Schemes).ThenInclude(scheme => scheme.Criteria)
            .Include(exam => exam.ModerationEvents)
            .AsSplitQuery()
            .FirstOrDefaultAsync(exam => exam.Id == examId, cancellationToken)
            .ConfigureAwait(false);
    }
}
