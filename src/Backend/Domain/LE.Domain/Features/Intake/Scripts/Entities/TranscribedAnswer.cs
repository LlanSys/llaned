using System.Diagnostics.CodeAnalysis;
using LE.Domain.Features.Intake.Common;

namespace LE.Domain.Features.Intake.Scripts.Entities;

/// <summary>An answer read from a script for one gradable target. A person may accept or correct it.</summary>
public class TranscribedAnswer : IntakeEntity
{
    public const int TextMaxLength = 8000;

    [SetsRequiredMembers]
    protected TranscribedAnswer()
    {
    }

    [SetsRequiredMembers]
    internal TranscribedAnswer(Guid scriptId, AnswerReading reading, string extractor)
    {
        ScriptId = scriptId;
        QuestionId = reading.QuestionId;
        PartId = reading.PartId;
        Label = IntakeText.Clip(reading.Label, 40);
        Text = IntakeText.Clip(reading.Text, TextMaxLength);
        Confidence = Math.Round(Math.Clamp(reading.Confidence, 0m, 1m), 4);
        PageRefs = IntakeText.Clip(reading.PageRefs, 200);
        Extractor = IntakeText.Clip(extractor, 64);
    }

    public Guid ScriptId
    {
        get; private set;
    }
    public Guid QuestionId
    {
        get; private set;
    }
    public Guid? PartId
    {
        get; private set;
    }
    public string Label { get; private set; } = string.Empty;
    public string Text { get; private set; } = string.Empty;
    public decimal Confidence
    {
        get; private set;
    }
    public string Extractor { get; private set; } = string.Empty;
    public string PageRefs { get; private set; } = string.Empty;
    public bool IsVerified
    {
        get; private set;
    }
    public bool IsCorrected
    {
        get; private set;
    }
    public string? VerifiedBy
    {
        get; private set;
    }
    public DateTimeOffset? VerifiedAt
    {
        get; private set;
    }

    internal void Verify(string actorId, string? correctedText, DateTimeOffset now)
    {
        if (correctedText is not null)
        {
            var text = IntakeText.Clip(correctedText, TextMaxLength + 1);

            if (text.Length > TextMaxLength)
            {
                throw new IntakeRuleException($"An answer cannot exceed {TextMaxLength} characters.");
            }

            IsCorrected = !string.Equals(text, Text, StringComparison.Ordinal);
            Text = text;
        }

        IsVerified = true;
        VerifiedBy = actorId;
        VerifiedAt = now;
    }
}
