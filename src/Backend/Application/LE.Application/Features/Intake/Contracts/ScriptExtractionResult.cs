using LE.Domain.Features.Intake.Scripts.Entities;

namespace LE.Application.Features.Intake.Contracts;

/// <summary>The extractor that ran and one reading per gradable target.</summary>
public sealed record ScriptExtractionResult(string Extractor, IReadOnlyList<AnswerReading> Answers);
