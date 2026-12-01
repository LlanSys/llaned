using System.Globalization;
using System.Text.Json;

namespace LE.Application.Features.Grading.Scoring;

/// <summary>
/// Parses and validates the model's JSON in code before any of it is used. Unknown fields are ignored; wrong types,
/// a missing answers array or invalid JSON make the whole response invalid.
/// </summary>
public static class GradingResponseParser
{
    public static ParsedGradingResponse Parse(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return new ParsedGradingResponse(null, "The model returned no output.");
        }

        try
        {
            using var document = JsonDocument.Parse(Unwrap(json));

            if (document.RootElement.ValueKind != JsonValueKind.Object
                || !document.RootElement.TryGetProperty("answers", out var answers)
                || answers.ValueKind != JsonValueKind.Array)
            {
                return new ParsedGradingResponse(null, "The model output has no answers list.");
            }

            var readings = new List<ModelAnswerReading>();

            foreach (var item in answers.EnumerateArray())
            {
                if (item.ValueKind != JsonValueKind.Object || String(item, "label") is not { Length: > 0 } label)
                {
                    return new ParsedGradingResponse(null, "An answer in the model output has no label.");
                }

                readings.Add(new ModelAnswerReading(
                    label,
                    String(item, "transcription") ?? string.Empty,
                    Strings(item, "chosen_options"),
                    Bool(item, "has_diagram"),
                    Integers(item, "page_refs"),
                    Bool(item, "unreadable"),
                    Math.Clamp(Number(item, "confidence") ?? 0m, 0m, 1m),
                    Criteria(item)));
            }

            return new ParsedGradingResponse(readings, null);
        }
        catch (JsonException)
        {
            return new ParsedGradingResponse(null, "The model output is not valid JSON.");
        }
        catch (InvalidOperationException)
        {
            return new ParsedGradingResponse(null, "The model output does not match the expected shape.");
        }
        catch (FormatException)
        {
            return new ParsedGradingResponse(null, "The model output has a number that cannot be read.");
        }
    }

    /// <summary>Accepts output wrapped in a Markdown code fence, which some providers add around JSON.</summary>
    private static string Unwrap(string json)
    {
        var text = json.Trim();

        if (!text.StartsWith("```", StringComparison.Ordinal))
        {
            return text;
        }

        var start = text.IndexOf('\n', StringComparison.Ordinal);
        var end = text.LastIndexOf("```", StringComparison.Ordinal);
        return start >= 0 && end > start ? text[(start + 1)..end].Trim() : text;
    }

    private static List<ModelCriterionScore> Criteria(JsonElement item)
    {
        if (!item.TryGetProperty("criteria", out var criteria) || criteria.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        var scores = new List<ModelCriterionScore>();

        foreach (var entry in criteria.EnumerateArray())
        {
            if (entry.ValueKind != JsonValueKind.Object || Number(entry, "criterion") is not { } number || Number(entry, "score") is not { } score)
            {
                throw new InvalidOperationException("A criterion score is incomplete.");
            }

            scores.Add(new ModelCriterionScore((int)number, score, String(entry, "reason") ?? string.Empty));
        }

        return scores;
    }

    private static string? String(JsonElement item, string name)
    {
        return item.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString()?.Trim() : null;
    }

    private static bool Bool(JsonElement item, string name)
    {
        return item.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.True;
    }

    private static decimal? Number(JsonElement item, string name)
    {
        if (!item.TryGetProperty(name, out var value))
        {
            return null;
        }

        return value.ValueKind switch
        {
            JsonValueKind.Number => value.GetDecimal(),
            JsonValueKind.String when decimal.TryParse(value.GetString(), NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed) => parsed,
            _ => null
        };
    }

    private static List<string> Strings(JsonElement item, string name)
    {
        if (!item.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        return value.EnumerateArray().Where(entry => entry.ValueKind == JsonValueKind.String).Select(entry => entry.GetString()!.Trim())
            .Where(entry => entry.Length > 0).ToList();
    }

    private static List<int> Integers(JsonElement item, string name)
    {
        if (!item.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        return value.EnumerateArray().Where(entry => entry.ValueKind == JsonValueKind.Number && entry.TryGetInt32(out _))
            .Select(entry => entry.GetInt32()).Where(page => page > 0).Distinct().Order().ToList();
    }
}
