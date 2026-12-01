namespace LE.GradingEval;

/// <summary>One answer: the lecturer's mark, the model-assisted grade, and whether it was flagged for review.</summary>
internal sealed record AnswerComparison(string Script, string Label, decimal Lecturer, decimal Grade, decimal MaxMarks, bool Flagged)
{
    public decimal Error => Math.Abs(Grade - Lecturer);
}
