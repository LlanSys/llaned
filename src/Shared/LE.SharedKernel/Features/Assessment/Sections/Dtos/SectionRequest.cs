namespace LE.SharedKernel.Features.Assessment.Sections.Dtos;

public sealed class SectionRequest
{
    public string Title { get; set; } = string.Empty;
    public string? Instructions { get; set; }
    public int Order { get; set; }

    /// <summary>Empty for "answer all"; otherwise the N in "answer any N of M".</summary>
    public int? RequiredAnswers { get; set; }
}
