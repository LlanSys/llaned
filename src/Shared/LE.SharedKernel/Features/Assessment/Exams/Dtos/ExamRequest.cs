namespace LE.SharedKernel.Features.Assessment.Exams.Dtos;

/// <summary>Creates an exam (CourseOfferingId required) or updates its details (CourseOfferingId ignored).</summary>
public sealed class ExamRequest
{
    public Guid CourseOfferingId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Kind { get; set; } = "Cat";
    public string? Instructions { get; set; }
    public int DurationMinutes { get; set; } = 60;
    public DateOnly? ScheduledOn { get; set; }
}
