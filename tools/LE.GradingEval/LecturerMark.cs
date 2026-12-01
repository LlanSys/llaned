namespace LE.GradingEval;

/// <summary>The lecturer's mark for one target on one script.</summary>
internal sealed record LecturerMark(string Script, string Label, decimal Marks);
