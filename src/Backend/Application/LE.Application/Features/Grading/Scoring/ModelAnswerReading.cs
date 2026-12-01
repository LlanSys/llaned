namespace LE.Application.Features.Grading.Scoring;

/// <summary>
/// What the model reported for one target label: the transcription, chosen options, diagram flag, pages, whether it
/// was unreadable or missing, its confidence and its rubric criterion scores.
/// </summary>
public sealed record ModelAnswerReading(
    string Label,
    string Transcription,
    IReadOnlyList<string> ChosenOptions,
    bool HasDiagram,
    IReadOnlyList<int> PageRefs,
    bool Unreadable,
    decimal Confidence,
    IReadOnlyList<ModelCriterionScore> Criteria);
