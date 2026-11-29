namespace LE.SharedKernel.Features.Assessment.Exams.Dtos;

/// <summary>
/// One printed question or part label in booklet order, as Intake uses it to segment a script. PrintedLabel is what
/// the booklet shows ("1", "(a)"); Label is the full target label ("1(a)"). Only gradable anchors receive answers.
/// </summary>
public sealed record ExamAnchorResponse(
    Guid QuestionId,
    Guid? PartId,
    string PrintedLabel,
    string Label,
    string Stem,
    string Type,
    bool IsGradable,
    int Depth,
    IReadOnlyList<string> OptionLabels);
