using LE.Domain.Features.Intake.Scripts.Entities;
using LE.Domain.Features.Intake.Scripts.Enums;

namespace LE.Application.Features.Intake.Matching;

/// <summary>The student every page agrees on, or the problem that stops matching; plus what was read per page.</summary>
public sealed record QrMatchResult(Guid? StudentId, IntakeExceptionKind? Problem, string Detail, IReadOnlyList<PageReading> Pages)
{
    public bool IsMatch => StudentId is not null && Problem is null;
}
