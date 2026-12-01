using LE.SharedKernel.Features.Assessment.Exams.Dtos;
using LE.SharedKernel.Features.Assessment.Questions.Dtos;
using LE.SharedKernel.Features.Assessment.Schemes.Dtos;

namespace LE.Application.Features.Assessment.Grading;

/// <summary>
/// Named Assessment read for Grading: one exam's gradable targets with their marks, its printed anchors (labels and
/// stems) and one marking scheme version with its answers and rubric criteria.
/// </summary>
public sealed record MarkingSchemeForGrading(
    Guid ExamId,
    Guid CourseOfferingId,
    string Title,
    int SchemeVersion,
    decimal TotalMarks,
    IReadOnlyList<GradableTargetResponse> Targets,
    IReadOnlyList<ExamAnchorResponse> Anchors,
    SchemeResponse Scheme);
