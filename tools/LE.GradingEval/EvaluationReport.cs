using System.Globalization;
using System.Text;

namespace LE.GradingEval;

/// <summary>Agreement with the lecturer per question and overall, with review flags, tokens, cost and time.</summary>
internal sealed class EvaluationReport(string provider, string model, IReadOnlyList<AnswerComparison> answers, long inputTokens, long outputTokens,
    decimal cost, TimeSpan elapsed, int scripts)
{
    public void Print(TextWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        var invariant = CultureInfo.InvariantCulture;
        writer.WriteLine(string.Create(invariant, $"Provider {provider}, model {model}: {scripts} scripts, {answers.Count} answers."));
        writer.WriteLine();
        writer.WriteLine("Question  Answers  Exact  MAE    Flagged");

        foreach (var group in answers.GroupBy(answer => answer.Label).OrderBy(group => group.Key, StringComparer.OrdinalIgnoreCase))
        {
            writer.WriteLine(string.Create(invariant,
                $"{group.Key,-9} {group.Count(),7}  {group.Count(answer => answer.Error == 0m),5}  {group.Average(answer => answer.Error),5:0.00}  {group.Count(answer => answer.Flagged),7}"));
        }

        writer.WriteLine();

        if (answers.Count > 0)
        {
            writer.WriteLine(string.Create(invariant,
                $"Exact match {answers.Count(answer => answer.Error == 0m) * 100m / answers.Count:0.0}%, mean absolute error {answers.Average(answer => answer.Error):0.00} marks, flagged for review {answers.Count(answer => answer.Flagged)}."));
        }

        writer.WriteLine(string.Create(invariant,
            $"Tokens {inputTokens:N0} in / {outputTokens:N0} out, estimated ${cost:0.0000}, {elapsed.TotalSeconds:0.0} s ({(scripts == 0 ? 0 : elapsed.TotalSeconds / scripts):0.0} s per script)."));
    }

    public string ToCsv()
    {
        var text = new StringBuilder("script,label,lecturer,grade,max,flagged\n");

        foreach (var answer in answers)
        {
            text.Append(CultureInfo.InvariantCulture,
                $"{Escape(answer.Script)},{Escape(answer.Label)},{answer.Lecturer},{answer.Grade},{answer.MaxMarks},{(answer.Flagged ? "yes" : "no")}\n");
        }

        return text.ToString();
    }

    private static string Escape(string value)
    {
        return value.Contains(',', StringComparison.Ordinal) || value.Contains('"', StringComparison.Ordinal)
            ? "\"" + value.Replace("\"", "\"\"", StringComparison.Ordinal) + "\""
            : value;
    }
}
