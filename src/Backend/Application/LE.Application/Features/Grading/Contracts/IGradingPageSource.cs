using LE.Application.Features.Intake.Grading;

namespace LE.Application.Features.Grading.Contracts;

/// <summary>
/// Loads a script's page images for grading from Intake storage, downscaled to the configured long edge. A page whose
/// stored image is missing is rendered again from the original PDF.
/// </summary>
public interface IGradingPageSource
{
    Task<IReadOnlyList<GradingPageImage>> LoadAsync(ScriptForGrading script, CancellationToken cancellationToken);

    Task<GradingPageImage?> LoadPageAsync(ScriptForGrading script, int pageNumber, CancellationToken cancellationToken);
}
