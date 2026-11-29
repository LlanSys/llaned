namespace LE.SharedKernel.Features.Intake.Exceptions.Dtos;

/// <summary>
/// Resolves an exception: AssignStudent (StudentId), Accept or Correct (Text) a low-confidence answer, or Dismiss.
/// Dismissing anything other than a low-confidence answer excludes the script from grading.
/// </summary>
public sealed class ResolveExceptionRequest
{
    public string Action { get; set; } = "Accept";
    public Guid? StudentId
    {
        get; set;
    }
    public string? Text
    {
        get; set;
    }
    public string? Note
    {
        get; set;
    }
}
