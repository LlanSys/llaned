using LE.SharedKernel.Features.Intake.Batches.Dtos;
using LE.SharedKernel.Features.Intake.Exceptions.Dtos;

namespace LE.SharedKernel.Features.Intake.Scripts.Dtos;

/// <summary>A script with its pages, transcribed answers and exceptions.</summary>
public sealed record ScriptDetailResponse(
    ScriptSummaryResponse Summary,
    IReadOnlyList<ScriptPageResponse> Pages,
    IReadOnlyList<TranscribedAnswerResponse> Answers,
    IReadOnlyList<IntakeExceptionResponse> Exceptions,
    IntakePermissionsResponse Can);
