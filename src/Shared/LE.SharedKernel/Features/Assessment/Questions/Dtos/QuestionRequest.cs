namespace LE.SharedKernel.Features.Assessment.Questions.Dtos;

public sealed class QuestionRequest
{
    public string Number { get; set; } = string.Empty;
    public int Order { get; set; }
    public string Type { get; set; } = "ShortText";
    public string Stem { get; set; } = string.Empty;
    public decimal MaxMarks { get; set; } = 1;

    /// <summary>Option texts in order; labels A, B, C… are assigned by position.</summary>
    public List<string> Options { get; set; } = [];

    public List<PartRequest> Parts { get; set; } = [];
}
