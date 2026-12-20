using System.Text.Json.Nodes;
using LE.Application.Features.Assessment.Grading;
using LE.Application.Features.Intake.Grading;
using LE.SharedKernel.Features.Assessment.Exams.Dtos;
using LE.SharedKernel.Features.Assessment.Questions.Dtos;
using LE.SharedKernel.Features.Assessment.Schemes.Dtos;
using LE.SharedKernel.Features.Intake.Scripts.Dtos;

namespace LE.Tests.Unit.Features.Grading;

/// <summary>A small exam with one target of each kind, its scheme and a matching script.</summary>
internal static class GradingTestData
{
    public static readonly Guid Mcq = Guid.Parse("00000000-0000-7000-8000-000000000001");
    public static readonly Guid Multi = Guid.Parse("00000000-0000-7000-8000-000000000002");
    public static readonly Guid TrueFalse = Guid.Parse("00000000-0000-7000-8000-000000000003");
    public static readonly Guid Short = Guid.Parse("00000000-0000-7000-8000-000000000004");
    public static readonly Guid Numeric = Guid.Parse("00000000-0000-7000-8000-000000000005");
    public static readonly Guid Essay = Guid.Parse("00000000-0000-7000-8000-000000000006");

    public static MarkingSchemeForGrading Scheme(string title = "CAT 1", bool partialCredit = true, bool caseSensitive = false)
    {
        IReadOnlyList<GradableTargetResponse> targets =
        [
            new(Mcq, null, "1", "Mcq", 2m, ["A", "B", "C"]),
            new(Multi, null, "2", "MultiSelect", 3m, ["A", "B", "C", "D"]),
            new(TrueFalse, null, "3", "TrueFalse", 1m, []),
            new(Short, null, "4", "ShortText", 2m, []),
            new(Numeric, null, "5", "Numeric", 2m, []),
            new(Essay, null, "6", "Essay", 10m, [])
        ];

        IReadOnlyList<ExamAnchorResponse> anchors = targets.Select(target => new ExamAnchorResponse(target.QuestionId, null, target.Label, target.Label,
            $"Question {target.Label} stem.", target.Type, true, 0, target.OptionLabels)).ToList();

        var answers = new List<SchemeAnswerResponse>
        {
            new(Mcq, null, "Mcq", ["B"], false, [], false, null, null, null, null),
            new(Multi, null, "MultiSelect", ["A", "C", "D"], partialCredit, [], false, null, null, null, null),
            new(TrueFalse, null, "TrueFalse", ["True"], false, [], false, null, null, null, null),
            new(Short, null, "ShortText", [], false, ["Last in, first out", "LIFO"], caseSensitive, null, null, null, null),
            new(Numeric, null, "Numeric", [], false, [], false, 12.5m, 0.1m, "m", null),
            new(Essay, null, "Essay", [], false, [], false, null, null, null, "Stacks are LIFO; queues are FIFO.")
        };

        var criteria = new List<RubricCriterionResponse>
        {
            new(Essay, null, 0, "Explains a stack", 4m, null),
            new(Essay, null, 1, "Explains a queue", 4m, null),
            new(Essay, null, 2, "Compares them", 2m, "0: none; 1: partial; 2: clear")
        };

        return new MarkingSchemeForGrading(Guid.CreateVersion7(), Guid.CreateVersion7(), title, 1, 20m, targets, anchors,
            new SchemeResponse(1, "Active", null, "lead-1", DateTimeOffset.UnixEpoch, answers, criteria));
    }

    public static ScriptForGrading Script(string? extractor = "Fake", IReadOnlyList<TranscribedAnswerResponse>? answers = null)
    {
        return new ScriptForGrading(Guid.CreateVersion7(), Guid.CreateVersion7(), "CSC/1", 2, "intake/original.pdf", new string('A', 64), 1024,
            extractor, [new ScriptPageForGrading(1, "page-1"), new ScriptPageForGrading(2, "page-2")], answers ?? []);
    }

    public static TranscribedAnswerResponse Transcribed(Guid questionId, string text, decimal confidence = 1m)
    {
        return new TranscribedAnswerResponse(Guid.CreateVersion7(), questionId, null, "x", text, confidence, "PdfText", "1", false, false);
    }

    /// <summary>A valid model response reading every target as the scheme expects, with full essay criteria.</summary>
    public static string PerfectJson(decimal confidence = 0.95m, bool diagram = false)
    {
        var c = confidence.ToString(System.Globalization.CultureInfo.InvariantCulture);
        var d = diagram ? "true" : "false";
        return "{\"answers\":["
            + Answer("1", "B", "[\"B\"]", c, d, "[]") + ","
            + Answer("2", "A, C, D", "[\"A\",\"C\",\"D\"]", c, d, "[]") + ","
            + Answer("3", "True", "[\"True\"]", c, d, "[]") + ","
            + Answer("4", "LIFO", "[]", c, d, "[]") + ","
            + Answer("5", "12.5 m", "[]", c, d, "[]") + ","
            + Answer("6", "Stacks pop last in.", "[]", c, d,
                "[{\"criterion\":1,\"score\":4,\"reason\":\"Clear.\"},{\"criterion\":2,\"score\":3.5,\"reason\":\"Mostly.\"},{\"criterion\":3,\"score\":2,\"reason\":\"Yes.\"}]")
            + "]}";
    }

    /// <summary>The perfect response with only the named labels, as when a model leaves the others out.</summary>
    public static string JsonFor(params string[] labels)
    {
        var answers = JsonNode.Parse(PerfectJson())!["answers"]!.AsArray()
            .Where(answer => labels.Contains(answer!["label"]!.GetValue<string>(), StringComparer.Ordinal))
            .Select(answer => answer!.DeepClone()).ToArray();

        return new JsonObject { ["answers"] = new JsonArray(answers) }.ToJsonString();
    }

    private static string Answer(string label, string transcription, string chosen, string confidence, string diagram, string criteria)
    {
        return $"{{\"label\":\"{label}\",\"transcription\":\"{transcription}\",\"chosen_options\":{chosen},\"has_diagram\":{diagram},"
            + $"\"page_refs\":[1],\"unreadable\":false,\"confidence\":{confidence},\"criteria\":{criteria}}}";
    }
}
