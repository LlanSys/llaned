namespace LE.Application.Features.Intake.Common;

/// <summary>A signed-in student account and the roster student it signs in for, taken from the live student_id claim, never from a request.</summary>
public sealed record StudentActor(string UserId, Guid StudentId);
