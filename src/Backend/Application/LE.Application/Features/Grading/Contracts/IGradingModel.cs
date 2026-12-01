namespace LE.Application.Features.Grading.Contracts;

/// <summary>
/// A vision model that reads a script's page images against the grading prompt and returns structured JSON. Every
/// provider receives the same prompt and schema; the response is validated by the caller before use.
/// </summary>
public interface IGradingModel
{
    /// <summary>The provider name recorded on runs and grades (for example BedrockClaude).</summary>
    string Provider
    {
        get;
    }

    string Model
    {
        get;
    }

    Task<GradingModelResult> GradeAsync(GradingModelRequest request, CancellationToken cancellationToken);
}
