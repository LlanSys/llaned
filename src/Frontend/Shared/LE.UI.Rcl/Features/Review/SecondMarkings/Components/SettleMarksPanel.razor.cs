using LE.SharedKernel.Features.Review.SecondMarkings.Dtos;
using Microsoft.AspNetCore.Components;

namespace LE.UI.Rcl.Features.Review.SecondMarkings.Components;

/// <summary>Both markers' marks side by side, with the fields to suggest, accept or decide the marks that stand.</summary>
public partial class SettleMarksPanel
{
    private Dictionary<Guid, decimal?> _marks = [];
    private string? _version;
    private string? _reason;

    [Parameter]
    [EditorRequired]
    public SecondMarkingDetailResponse Script { get; set; } = default!;

    [Parameter]
    public bool Busy
    {
        get; set;
    }

    /// <summary>A suggestion, or the third marker's decision.</summary>
    [Parameter]
    public EventCallback<SettleMarksRequest> Settle
    {
        get; set;
    }

    [Parameter]
    public EventCallback Accept
    {
        get; set;
    }

    [Parameter]
    public EventCallback<string> SendToThirdMarker
    {
        get; set;
    }

    private bool CanSettle => Script.CanPropose || Script.CanDecide;

    private bool HasReason => !string.IsNullOrWhiteSpace(_reason);

    private bool ShowSuggested => Script.ProposedBy is not null && Script.Status != "Settled";

    protected override void OnParametersSet()
    {
        if (_version == Script.RowVersion)
        {
            return;
        }

        // Questions both markers agree on are filled in; the others need a deliberate choice.
        _version = Script.RowVersion;
        _reason = null;
        _marks = Script.Answers.ToDictionary(answer => answer.AnswerId, answer => answer.ProposedMark ?? (answer.FirstMark == answer.Mark ? answer.Mark : null));
    }

    private Task SettleAsync()
    {
        return Settle.InvokeAsync(new SettleMarksRequest
        {
            Marks = _marks.Select(mark => new SettledMarkRequest { AnswerId = mark.Key, Mark = mark.Value ?? 0m }).ToList(),
            Reason = _reason ?? string.Empty,
            RowVersion = Script.RowVersion
        });
    }
}
