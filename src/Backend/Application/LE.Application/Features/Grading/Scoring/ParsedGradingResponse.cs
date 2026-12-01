namespace LE.Application.Features.Grading.Scoring;

/// <summary>The readings parsed from the model's JSON, or the reason the JSON could not be used.</summary>
public sealed record ParsedGradingResponse(IReadOnlyList<ModelAnswerReading>? Answers, string? Error)
{
    public bool IsValid => Answers is not null;
}
