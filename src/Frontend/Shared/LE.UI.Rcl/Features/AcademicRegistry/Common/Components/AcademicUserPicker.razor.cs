using LE.UI.Rcl.Features.AcademicRegistry.Common.Services;
using Microsoft.AspNetCore.Components;

namespace LE.UI.Rcl.Features.AcademicRegistry.Common.Components;

public partial class AcademicUserPicker
{
    private AcademicUser? _selected;

    [Parameter]
    public string Label { get; set; } = "User";

    [Parameter]
    public string? UserId { get; set; }

    [Parameter]
    public EventCallback<string?> UserIdChanged { get; set; }

    [Inject]
    private IAcademicUserDirectory Directory { get; set; } = default!;

    protected override async Task OnParametersSetAsync()
    {
        if (string.IsNullOrEmpty(UserId))
        {
            _selected = null;
            return;
        }

        if (_selected?.Id == UserId || !Directory.CanSearch)
        {
            return;
        }

        var resolved = await Directory.ResolveAsync([UserId], CancellationToken.None);
        _selected = resolved.GetValueOrDefault(UserId) ?? new AcademicUser(UserId, "Unknown user", null);
    }

    private Task<IEnumerable<AcademicUser>> SearchAsync(string? term, CancellationToken cancellationToken)
    {
        return SearchCoreAsync(term, cancellationToken);
    }

    private async Task<IEnumerable<AcademicUser>> SearchCoreAsync(string? term, CancellationToken cancellationToken)
    {
        return await Directory.SearchAsync(term, cancellationToken);
    }

    private Task OnSelectedAsync(AcademicUser? user)
    {
        _selected = user;
        return UserIdChanged.InvokeAsync(user?.Id);
    }
}
