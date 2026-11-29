namespace LE.SharedKernel.Features.Assessment.Schemes.Dtos;

public sealed class SchemeRequest
{
    public List<SchemeAnswerRequest> Answers { get; set; } = [];
    public List<RubricCriterionRequest> Criteria { get; set; } = [];
}
