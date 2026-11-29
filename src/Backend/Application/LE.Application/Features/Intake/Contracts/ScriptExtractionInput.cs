using LE.SharedKernel.Features.Assessment.Exams.Dtos;

namespace LE.Application.Features.Intake.Contracts;

/// <summary>The original PDF, its rendered pages and the exam's printed anchors in booklet order.</summary>
public sealed record ScriptExtractionInput(
    ReadOnlyMemory<byte> Pdf,
    IReadOnlyList<ScriptPageContent> Pages,
    IReadOnlyList<ExamAnchorResponse> Anchors);
