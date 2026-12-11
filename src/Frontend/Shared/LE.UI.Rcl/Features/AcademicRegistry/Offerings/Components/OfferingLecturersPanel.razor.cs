using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;
using LE.SharedKernel.Features.IAM.Users;
using LE.SharedKernel.Validation.Features.AcademicRegistry.Offerings.Validators;
using LE.UI.Rcl.Features.AcademicRegistry.Common.Services;
using LE.UI.Rcl.Features.AcademicRegistry.Offerings.Services;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace LE.UI.Rcl.Features.AcademicRegistry.Offerings.Components;

public partial class OfferingLecturersPanel
{
    private readonly AssignLecturerRequestValidator _validator = new();
    private readonly InviteLecturerRequestValidator _inviteValidator = new();
    private AssignLecturerRequest _assign = new();
    private InviteLecturerRequest _invite = new();
    private bool _inviting;
    private string? _inviteProblem;
    private AcademicUser? _existing;
    private IReadOnlyDictionary<string, AcademicUser> _users = new Dictionary<string, AcademicUser>();
    private bool _busy;

    [Parameter]
    [EditorRequired]
    public OfferingDetailResponse Detail { get; set; } = default!;

    [Parameter]
    public bool CanManage
    {
        get; set;
    }

    [Parameter]
    public EventCallback<OfferingDetailResponse> Changed
    {
        get; set;
    }

    [Parameter]
    public EventCallback Closed
    {
        get; set;
    }

    [Inject]
    private ICourseOfferingsClient Client { get; set; } = default!;

    [Inject]
    private IAcademicUserDirectory Users { get; set; } = default!;

    [Inject]
    private ISnackbar Snackbar { get; set; } = default!;

    private async Task AssignAsync()
    {
        var validation = await _validator.ValidateAsync(_assign);

        if (!validation.IsValid)
        {
            Snackbar.Add(validation.Errors[0].ErrorMessage, Severity.Warning);
            return;
        }

        if (await ApplyAsync(Client.AssignLecturerAsync(Detail.Offering.Id, _assign)))
        {
            _assign = new AssignLecturerRequest();
        }
    }

    private void StartInvite()
    {
        _invite = new InviteLecturerRequest();
        _inviteProblem = null;
        _existing = null;
        _inviting = true;
    }

    private void CancelInvite()
    {
        _inviting = false;
        _inviteProblem = null;
        _existing = null;
    }

    private async Task InviteAsync()
    {
        _inviteProblem = null;
        _existing = null;
        var validation = await _inviteValidator.ValidateAsync(_invite);

        if (!validation.IsValid)
        {
            _inviteProblem = validation.Errors[0].ErrorMessage;
            return;
        }

        _busy = true;
        var response = await Client.InviteLecturerAsync(Detail.Offering.Id, _invite);
        _busy = false;

        if (response.IsSuccess && response.Data is not null)
        {
            Snackbar.Add(response.Message ?? "Lecturer invited.", Severity.Success);
            _inviting = false;
            await Changed.InvokeAsync(response.Data);
            return;
        }

        if (response.Error?.Code == LecturerInvitationErrors.ExistingAccount)
        {
            // Offer the existing account instead of a duplicate.
            var email = _invite.Email.Trim();
            var matches = await Users.SearchAsync(email, CancellationToken.None);
            _existing = matches.FirstOrDefault(user => string.Equals(user.Email, email, StringComparison.OrdinalIgnoreCase));
        }

        _inviteProblem = _existing is null
            ? response.Error?.Code == LecturerInvitationErrors.ExistingAccount
                ? $"{response.Message} Their account is switched off; ask your administrator to switch it back on."
                : response.Message ?? "The lecturer could not be invited."
            : null;
    }

    private async Task AssignExistingAsync()
    {
        if (_existing is null)
        {
            return;
        }

        var request = new AssignLecturerRequest { UserId = _existing.Id, Role = _invite.Role };

        if (await ApplyAsync(Client.AssignLecturerAsync(Detail.Offering.Id, request)))
        {
            CancelInvite();
        }
    }

    private Task<bool> ResendAsync(string userId)
    {
        return ApplyAsync(Client.ResendInvitationAsync(Detail.Offering.Id, userId));
    }

    private bool IsInvited(string userId)
    {
        return _users.TryGetValue(userId, out var user) && user.Invited;
    }

    private Task<bool> UnassignAsync(string userId)
    {
        return ApplyAsync(Client.UnassignLecturerAsync(Detail.Offering.Id, userId));
    }

    private Task<bool> ChangeStatusAsync(bool activate)
    {
        return ApplyAsync(Client.ChangeStatusAsync(Detail.Offering.Id, activate));
    }

    private async Task<bool> ApplyAsync(Task<AppResponse<OfferingDetailResponse>> operation)
    {
        _busy = true;
        var response = await operation;
        _busy = false;
        Snackbar.Add(response.Message ?? (response.IsSuccess ? "Saved." : "Could not save."), response.IsSuccess ? Severity.Success : Severity.Error);

        if (response.IsSuccess && response.Data is not null)
        {
            await Changed.InvokeAsync(response.Data);
            return true;
        }

        return false;
    }

    protected override async Task OnParametersSetAsync()
    {
        var ids = Detail.Lecturers.Select(item => item.UserId).Distinct(StringComparer.Ordinal).ToList();
        _users = await Users.ResolveAsync(ids, CancellationToken.None);
    }

    private string UserName(string userId)
    {
        return _users.TryGetValue(userId, out var user) ? user.Label : "Unknown user";
    }
}
