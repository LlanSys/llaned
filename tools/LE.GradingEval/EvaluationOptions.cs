namespace LE.GradingEval;

/// <summary>Command-line options for one evaluation run.</summary>
internal sealed record EvaluationOptions(
    string Scripts,
    string Marks,
    string Scheme,
    string Provider,
    string? Model,
    string? Settings,
    string? Output)
{
    public static EvaluationOptions? Parse(string[] args)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        for (var index = 0; index + 1 < args.Length; index += 2)
        {
            if (!args[index].StartsWith("--", StringComparison.Ordinal))
            {
                return null;
            }

            values[args[index][2..]] = args[index + 1];
        }

        if (!values.TryGetValue("scripts", out var scripts) || !values.TryGetValue("marks", out var marks) || !values.TryGetValue("scheme", out var scheme))
        {
            return null;
        }

        return new EvaluationOptions(scripts, marks, scheme, values.GetValueOrDefault("provider") ?? "Fake", values.GetValueOrDefault("model"),
            values.GetValueOrDefault("settings"), values.GetValueOrDefault("out"));
    }
}
