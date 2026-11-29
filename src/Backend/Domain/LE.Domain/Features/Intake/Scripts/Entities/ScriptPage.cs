using System.Diagnostics.CodeAnalysis;
using LE.Domain.Features.Intake.Common;

namespace LE.Domain.Features.Intake.Scripts.Entities;

/// <summary>A page of a script: its QR result and the rendered image used for review.</summary>
public class ScriptPage : IntakeEntity
{
    [SetsRequiredMembers]
    protected ScriptPage()
    {
    }

    [SetsRequiredMembers]
    internal ScriptPage(Guid scriptId, PageReading reading)
    {
        ScriptId = scriptId;
        PageNumber = reading.PageNumber;
        QrPayloadVerified = reading.QrPayloadVerified;
        QrStudentId = reading.QrStudentId;
        QrPage = reading.QrPage;
        ImageKey = reading.ImageKey;
    }

    public Guid ScriptId
    {
        get; private set;
    }
    public int PageNumber
    {
        get; private set;
    }
    public bool QrPayloadVerified
    {
        get; private set;
    }
    public Guid? QrStudentId
    {
        get; private set;
    }
    public int? QrPage
    {
        get; private set;
    }
    public string? ImageKey
    {
        get; private set;
    }
}
