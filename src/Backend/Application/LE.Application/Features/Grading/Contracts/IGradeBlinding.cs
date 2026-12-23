namespace LE.Application.Features.Grading.Contracts;

/// <summary>
/// Tells Grading which batches' suggested marks a person must not see yet, because they are about to mark the scripts
/// independently. Grading asks; the context that runs second marking answers.
/// </summary>
public interface IGradeBlinding
{
    Task<IReadOnlySet<Guid>> HiddenBatchesAsync(string userId, IReadOnlyCollection<GradedBatchKey> batches, CancellationToken cancellationToken);
}
