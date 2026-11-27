using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;
using LE.SharedKernel.Validation.Features.AcademicRegistry.Offerings.Validators;
using LE.UI.Rcl.Features.AcademicRegistry.Common.Services;
using LE.UI.Rcl.Features.AcademicRegistry.Offerings.Services;
using Microsoft.AspNetCore.Components;
using MudBlazor;

namespace LE.UI.Rcl.Features.AcademicRegistry.Offerings.Components;

public partial class OfferingLecturersPanel
{
    private readonly AssignLecturerRequestValidator _validator = new();
    private AssignLecturerRequest _assign = new();
    private IReadOnlyDictionary<string, AcademicUser> _users = new Dictionary<string, AcademicUser>();
    private bool _busy;

    [Parameter]
    [EditorRequired]
    public OfferingDetailResponse Detail { get; set; } = default!;

    [Parameter]
    public bool CanManage { get; set; }

    [Parameter]
    public EventCallback<OfferingDetailResponse> Changed { get; set; }

    [Parameter]
    public EventCallback Closed { get; set; }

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
