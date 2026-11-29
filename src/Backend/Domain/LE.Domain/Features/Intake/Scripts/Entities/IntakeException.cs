using System.Diagnostics.CodeAnalysis;
using LE.Domain.Features.Intake.Common;
using LE.Domain.Features.Intake.Scripts.Enums;

namespace LE.Domain.Features.Intake.Scripts.Entities;

/// <summary>A queue item: something about a script a person must resolve or dismiss.</summary>
public class IntakeException : IntakeEntity
{
    public const int DetailMaxLength = 500;
    public const int NoteMaxLength = 1000;

    [SetsRequiredMembers]
    protected IntakeException()
    {
    }

    [SetsRequiredMembers]
    internal IntakeException(Guid scriptId, Guid batchId, IntakeExceptionKind kind, string detail, Guid? answerId, DateTimeOffset now)
    {
        ScriptId = scriptId;
        BatchId = batchId;
        Kind = kind;
        Detail = IntakeText.Clip(detail, DetailMaxLength);
        AnswerId = answerId;
        RaisedAt = now;
        Status = IntakeExceptionStatus.Open;
    }

    public Guid ScriptId
    {
        get; private set;
    }
    public Guid BatchId
    {
        get; private set;
    }
    public IntakeExceptionKind Kind
    {
        get; private set;
    }
    public string Detail { get; private set; } = string.Empty;

    /// <summary>The low-confidence answer this exception is about, when Kind is LowConfidence.</summary>
    public Guid? AnswerId
    {
        get; private set;
    }

    public IntakeExceptionStatus Status
    {
        get; private set;
    }
    public DateTimeOffset RaisedAt
    {
        get; private set;
    }
    public string? Resolution
    {
        get; private set;
    }
    public string? ResolvedBy
    {
        get; private set;
    }
    public DateTimeOffset? ResolvedAt
    {
        get; private set;
    }
    public string? ResolutionNote
    {
        get; private set;
    }

    public bool IsOpen => Status == IntakeExceptionStatus.Open;

    public bool IsMatchProblem => Kind is IntakeExceptionKind.UnreadableQr or IntakeExceptionKind.QrMismatch
        or IntakeExceptionKind.UnknownStudent or IntakeExceptionKind.DuplicateStudent or IntakeExceptionKind.NotOnRoster;

    internal void Close(IntakeExceptionStatus status, string resolution, string actorId, string? note, DateTimeOffset now)
    {
        if (!IsOpen)
        {
            throw new IntakeRuleException("This exception is already closed.");
        }

        Status = status;
        Resolution = resolution;
        ResolvedBy = actorId;
        ResolvedAt = now;
        ResolutionNote = IntakeText.Optional(note, "Note", NoteMaxLength);
    }
}
