namespace LE.Domain.Features.Intake.Scripts.Entities;

/// <summary>One answer read by an extractor: its target, text, confidence (0 to 1) and the pages it came from.</summary>
public sealed record AnswerReading(Guid QuestionId, Guid? PartId, string Label, string Text, decimal Confidence, string PageRefs);
