namespace LE.Domain.Features.Reporting.Results;

/// <summary>An exam that counts towards an offering's results.</summary>
public sealed record ResultExam(Guid ExamId, string Title, ResultExamKind Kind);
