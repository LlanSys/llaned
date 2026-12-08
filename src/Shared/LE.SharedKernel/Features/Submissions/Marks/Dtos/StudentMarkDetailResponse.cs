namespace LE.SharedKernel.Features.Submissions.Marks.Dtos;

/// <summary>A student's released marks for one exam. Never add staff-only fields here: students receive every field.</summary>
public sealed record StudentMarkDetailResponse(StudentMarkResponse Summary, IReadOnlyList<StudentAnswerMarkResponse> Answers);
