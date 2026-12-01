using LE.SharedKernel.Features.Intake.Scripts.Dtos;

namespace LE.Application.Features.Intake.Grading;

/// <summary>A ready script: its student, original PDF (key, checksum, size), rendered pages and transcribed answers.</summary>
public sealed record ScriptForGrading(
    Guid ScriptId,
    Guid StudentId,
    string? RegistrationNumber,
    int PageCount,
    string OriginalKey,
    string Sha256,
    long SizeBytes,
    string? Extractor,
    IReadOnlyList<ScriptPageForGrading> Pages,
    IReadOnlyList<TranscribedAnswerResponse> Answers);
