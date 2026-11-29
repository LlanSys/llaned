namespace LE.SharedKernel.Features.Assessment.Questions.Dtos;

public sealed class PartRequest
{
    public string Label { get; set; } = string.Empty;
    public string Stem { get; set; } = string.Empty;
    public decimal MaxMarks { get; set; } = 1;
    public string Type { get; set; } = "ShortText";
    public List<string> Options { get; set; } = [];
    public List<PartRequest> Children { get; set; } = [];
}
