namespace LE.SharedKernel.Features.Assessment;

/// <summary>Wire values for assessment choices. They match the Domain enum names.</summary>
public static class AssessmentOptions
{
    public static IReadOnlyList<string> ExamKinds { get; } = ["Cat", "MainExam", "Supplementary"];
    public static IReadOnlyList<string> ExamStatuses { get; } = ["Draft", "InModeration", "ChangesRequested", "Approved", "Published", "Archived"];
    public static IReadOnlyList<string> QuestionTypes { get; } = ["Mcq", "MultiSelect", "TrueFalse", "ShortText", "Numeric", "Essay", "Structured"];
    public static IReadOnlyList<string> PartTypes { get; } = ["Mcq", "MultiSelect", "TrueFalse", "ShortText", "Numeric", "Essay"];

    public static bool IsOneOf(IReadOnlyList<string> options, string? value)
    {
        ArgumentNullException.ThrowIfNull(options);
        return value is not null && options.Contains(value, StringComparer.OrdinalIgnoreCase);
    }

    public static string Label(string value)
    {
        return value switch
        {
            "Cat" => "CAT",
            "MainExam" => "Main exam",
            "InModeration" => "In moderation",
            "ChangesRequested" => "Changes requested",
            "Mcq" => "Multiple choice (one answer)",
            "MultiSelect" => "Multiple choice (several answers)",
            "TrueFalse" => "True / false",
            "ShortText" => "Short answer",
            _ => value
        };
    }
}
