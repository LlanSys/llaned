namespace LE.SharedKernel.Features.Intake.Exceptions.Dtos;

/// <summary>An exception on a script, open or closed.</summary>
public sealed record IntakeExceptionResponse(
    Guid Id,
    Guid ScriptId,
    Guid BatchId,
    string Kind,
    string Detail,
    string Status,
    Guid? AnswerId,
    DateTimeOffset RaisedAt,
    string? Resolution,
    string? ResolvedBy,
    DateTimeOffset? ResolvedAt,
    string? ResolutionNote);
