namespace LE.SharedKernel.Features.Reporting.Marksheets.Dtos;

public sealed record MarksheetExamResponse(Guid ExamId, string Title, string Kind, bool Included);
