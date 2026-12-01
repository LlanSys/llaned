namespace LE.Application.Features.Grading.Contracts;

/// <summary>Completed with output, Refused by the model or its safeguards, or Truncated at the output limit.</summary>
public enum GradingModelOutcome
{
    Completed = 1,
    Refused = 2,
    Truncated = 3
}
