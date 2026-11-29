namespace LE.SharedKernel.Features.Assessment.Schemes.Dtos;

/// <summary>The expected answer for one target. Fill the fields that match the target's type.</summary>
public sealed class SchemeAnswerRequest
{
    public Guid QuestionId { get; set; }
    public Guid? PartId { get; set; }
    public List<string> CorrectOptions { get; set; } = [];
    public bool AllowPartialCredit { get; set; }
    public List<string> AcceptedAnswers { get; set; } = [];
    public bool CaseSensitive { get; set; }
    public decimal? NumericValue { get; set; }
    public decimal? Tolerance { get; set; }
    public string? Unit { get; set; }
    public string? ModelAnswer { get; set; }
}
