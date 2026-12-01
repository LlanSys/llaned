using System.Text.Json;
using LE.Application.Features.Assessment.Grading;
using LE.SharedKernel.Features.Assessment.Exams.Dtos;
using LE.SharedKernel.Features.Assessment.Questions.Dtos;
using LE.SharedKernel.Features.Assessment.Schemes.Dtos;

namespace LE.GradingEval;

/// <summary>Writes a sample scheme.json (the shape GetMarkingSchemeForGradingQuery returns) and marks.csv to start from.</summary>
internal static class SampleFiles
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web) { WriteIndented = true };

    public static void Write(string folder)
    {
        Directory.CreateDirectory(folder);
        var mcq = Guid.CreateVersion7();
        var essay = Guid.CreateVersion7();
        var scheme = new MarkingSchemeForGrading(Guid.CreateVersion7(), Guid.CreateVersion7(), "Data Structures CAT 1", 1, 12m,
            [new GradableTargetResponse(mcq, null, "1", "Mcq", 2m, ["A", "B"]), new GradableTargetResponse(essay, null, "2", "Essay", 10m, [])],
            [
                new ExamAnchorResponse(mcq, null, "1", "1", "Which structure is last in, first out?", "Mcq", true, 0, ["A", "B"]),
                new ExamAnchorResponse(essay, null, "2", "2", "Draw a stack after three pushes and one pop, and explain each step.", "Essay", true, 0, [])
            ],
            new SchemeResponse(1, "Active", null, "lecturer", DateTimeOffset.UtcNow,
            [
                new SchemeAnswerResponse(mcq, null, "Mcq", ["A"], false, [], false, null, null, null, null),
                new SchemeAnswerResponse(essay, null, "Essay", [], false, [], false, null, null, null, "Three boxes, the top one removed, with each step named.")
            ],
            [
                new RubricCriterionResponse(essay, null, 0, "Correct diagram", 6m, "6: all steps; 3: some steps; 0: none"),
                new RubricCriterionResponse(essay, null, 1, "Explains each step", 4m, null)
            ]));

        File.WriteAllText(Path.Combine(folder, "scheme.json"), JsonSerializer.Serialize(scheme, JsonOptions));

        File.WriteAllText(Path.Combine(folder, "marks.csv"), "script,label,marks\nstudent-001.pdf,1,2\nstudent-001.pdf,2,7.5\n");
    }
}
