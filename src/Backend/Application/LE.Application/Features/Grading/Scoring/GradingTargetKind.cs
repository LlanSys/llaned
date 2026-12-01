namespace LE.Application.Features.Grading.Scoring;

/// <summary>The question type of a gradable target, as Grading scores it.</summary>
public enum GradingTargetKind
{
    Mcq = 1,
    MultiSelect = 2,
    TrueFalse = 3,
    ShortText = 4,
    Numeric = 5,
    Essay = 6
}
