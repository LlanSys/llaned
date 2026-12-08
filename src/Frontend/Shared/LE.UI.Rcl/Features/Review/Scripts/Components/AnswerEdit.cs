using LE.SharedKernel.Features.Review.Scripts.Dtos;

namespace LE.UI.Rcl.Features.Review.Scripts.Components;

/// <summary>What the lecturer has typed for one answer, beside the saved values it started from.</summary>
public sealed class AnswerEdit
{
    private readonly decimal? _savedMark;
    private readonly string _savedReason;
    private readonly string _savedComment;

    public AnswerEdit(ReviewAnswerResponse answer)
    {
        ArgumentNullException.ThrowIfNull(answer);
        _savedMark = answer.FinalMark ?? answer.SuggestedMark;
        _savedReason = answer.InternalReason ?? string.Empty;
        _savedComment = answer.StudentComment ?? string.Empty;
        Mark = _savedMark;
        InternalReason = _savedReason;
        StudentComment = _savedComment;
    }

    public decimal? Mark
    {
        get; set;
    }

    public string? InternalReason
    {
        get; set;
    }

    public string? StudentComment
    {
        get; set;
    }

    public bool IsChanged => Mark != _savedMark || (InternalReason ?? string.Empty) != _savedReason || (StudentComment ?? string.Empty) != _savedComment;
}
