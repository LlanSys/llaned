using LE.SharedKernel.Features.Review.Batches.Dtos;
using LE.SharedKernel.Features.Review.SecondMarkings.Dtos;
using LE.UI.Rcl.Features.AcademicRegistry.Common.Services;
using LE.UI.Rcl.Features.Review.Common;
using LE.UI.Rcl.Features.Review.SecondMarkings.Services;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace LE.UI.Rcl.Features.Review.SecondMarkings.Components;

/// <summary>A batch's second marking: the lead's choice of scripts and markers, and where each script stands.</summary>
public partial class SecondMarkingPanel
{
    private static readonly string[] Scopes = ["Off", "Sample", "All"];
    private ReviewBatchDetailResponse? _loadedFor;
    private IReadOnlyList<SecondMarkerCandidateResponse> _candidates = [];
    private IReadOnlyDictionary<string, AcademicUser> _users = new Dictionary<string, AcademicUser>();
    private PlanSecondMarkingRequest? _edit;
    private int _page = 1;
    private bool _busy;

    [Parameter]
    [EditorRequired]
    public ReviewBatchDetailResponse Batch { get; set; } = default!;

    [Parameter]
    public EventCallback<ReviewBatchDetailResponse> Changed
    {
        get; set;
    }

    /// <summary>Someone else changed the batch, so the page should load it again.</summary>
    [Parameter]
    public EventCallback Outdated
    {
        get; set;
    }

    [Inject]
    private IAcademicPresentation Presentation { get; set; } = default!;

    [Inject]
    private ISecondMarkingClient Client { get; set; } = default!;

    [Inject]
    private IAcademicUserDirectory Users { get; set; } = default!;

    [Inject]
    private ISnackbar Snackbar { get; set; } = default!;

    private bool Started => Batch.Summary.Status == "InSecondMarking";

    private IEnumerable<SecondMarkingSummaryResponse> PageItems =>
        (Batch.SecondMarking?.Scripts ?? []).Skip((_page - 1) * Presentation.PageSize).Take(Presentation.PageSize);

    protected override async Task OnParametersSetAsync()
    {
        if (ReferenceEquals(_loadedFor, Batch))
        {
            return;
        }

        _loadedFor = Batch;
        _page = Math.Clamp(_page, 1, Math.Max(1, (int)Math.Ceiling((Batch.SecondMarking?.Scripts.Count ?? 0) / (double)Presentation.PageSize)));
        string?[] markers = [Batch.SecondMarking?.SecondMarkerId, Batch.SecondMarking?.ThirdMarkerId];
        _users = await Users.ResolveAsync(markers.OfType<string>().ToList(), CancellationToken.None);
    }

    private async Task EditAsync()
    {
        if (Batch.SecondMarking is not { } plan)
        {
            return;
        }

        _busy = true;
        var response = await Client.GetCandidatesAsync(Batch.Summary.Id);

        if (response.IsSuccess && response.Data is not null)
        {
            _candidates = response.Data;
            _users = await Users.ResolveAsync(_candidates.Select(item => item.UserId).ToList(), CancellationToken.None);
            _edit = new PlanSecondMarkingRequest
            {
                Scope = plan.Scope == "Off" ? "All" : plan.Scope,
                TolerancePercent = plan.TolerancePercent,
                SecondMarkerId = plan.SecondMarkerId,
                ThirdMarkerId = plan.ThirdMarkerId
            };
        }
        else
        {
            Snackbar.Add(ReviewUi.Message(response, "Could not load the course's lecturers."), Severity.Error);
        }

        _busy = false;
    }

    private async Task SaveAsync()
    {
        if (_edit is null)
        {
            return;
        }

        _busy = true;
        _edit.RowVersion = Batch.RowVersion;

        if (_edit.ThirdMarkerId == _edit.SecondMarkerId)
        {
            _edit.ThirdMarkerId = null;
        }

        var response = await Client.PlanAsync(Batch.Summary.Id, _edit);
        _busy = false;

        if (response.IsSuccess && response.Data is not null)
        {
            _edit = null;
            Snackbar.Add("Second marking saved.", Severity.Success);
            await Changed.InvokeAsync(response.Data);
            return;
        }

        var conflict = ReviewUi.IsConflict(response);
        Snackbar.Add(ReviewUi.Message(response, "Could not save second marking."), conflict ? Severity.Warning : Severity.Error);

        if (conflict)
        {
            await Outdated.InvokeAsync();
        }
    }

    private string Name(string? userId)
    {
        return userId is null ? "Not chosen" : _users.TryGetValue(userId, out var user) ? user.DisplayName : "Workspace user";
    }

    /// <summary>The lecturer's name; without access to the directory, their place among the course's lecturers tells them apart.</summary>
    private string Label(SecondMarkerCandidateResponse candidate)
    {
        var name = _users.TryGetValue(candidate.UserId, out var user) ? user.Label : $"Lecturer {_candidates.TakeWhile(item => item != candidate).Count() + 1}";
        return candidate.MarkedFirst ? $"{name} · {candidate.Role} · helped with the first marks" : $"{name} · {candidate.Role}";
    }
}
