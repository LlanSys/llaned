using LE.Domain.Features.Assessment.Exams.Entities;
using LE.Domain.Shared.Contracts.Repositories;

namespace LE.Domain.Features.Assessment.Exams.Contracts.Repositories;

public interface IExamRepository : IRepository<Exam>
{
    /// <summary>Loads the tracked exam aggregate with sections, questions, parts, options, schemes and the moderation log.</summary>
    Task<Exam?> LoadAsync(Guid examId, CancellationToken cancellationToken);
}
