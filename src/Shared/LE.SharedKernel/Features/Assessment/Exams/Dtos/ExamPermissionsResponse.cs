namespace LE.SharedKernel.Features.Assessment.Exams.Dtos;

/// <summary>What the signed-in user may do with this exam, from their offering role and permissions.</summary>
public sealed record ExamPermissionsResponse(bool Author, bool Moderate, bool Publish);
