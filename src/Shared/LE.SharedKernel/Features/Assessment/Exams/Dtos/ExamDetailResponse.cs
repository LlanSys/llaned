using LE.SharedKernel.Features.Assessment.Moderation.Dtos;
using LE.SharedKernel.Features.Assessment.Questions.Dtos;
using LE.SharedKernel.Features.Assessment.Schemes.Dtos;
using LE.SharedKernel.Features.Assessment.Sections.Dtos;

namespace LE.SharedKernel.Features.Assessment.Exams.Dtos;

public sealed record ExamDetailResponse(
    ExamSummaryResponse Summary,
    string? Instructions,
    int DurationMinutes,
    IReadOnlyList<SectionResponse> Sections,
    IReadOnlyList<GradableTargetResponse> Targets,
    SchemeResponse? CurrentScheme,
    IReadOnlyList<ModerationEventResponse> Log,
    ExamPermissionsResponse Can);
