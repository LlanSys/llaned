namespace LE.SharedKernel.Features.Intake.Scripts.Dtos;

/// <summary>An answer read for one gradable target, with its confidence (0 to 1).</summary>
public sealed record TranscribedAnswerResponse(
    Guid Id,
    Guid QuestionId,
    Guid? PartId,
    string Label,
    string Text,
    decimal Confidence,
    string Extractor,
    string PageRefs,
    bool IsVerified,
    bool IsCorrected);
