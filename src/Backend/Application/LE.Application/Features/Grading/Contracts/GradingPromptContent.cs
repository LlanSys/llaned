namespace LE.Application.Features.Grading.Contracts;

/// <summary>
/// The versioned prompt: system text, the per-script instructions (exam targets and rubrics), the JSON schema of the
/// expected output, and the version (a hash of the template and schema, recorded on every grade).
/// </summary>
public sealed record GradingPromptContent(string System, string Instructions, string Schema, string Version);
