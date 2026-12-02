using LE.SharedKernel.Features.Submissions;

namespace LE.UI.Blazor.Components.Layout;

/// <summary>
/// The student shell: no staff sidebar or workspace switcher, only the student's name and Sign Out. Pages render
/// inside the session check and the page error boundary like the staff shell.
/// </summary>
public partial class StudentLayout
{
    private bool _signingOut;

    protected override void OnInitialized()
    {
        AuthSession.AuthenticationChanged += OnAuthenticationChanged;
    }

    public void Dispose()
    {
        AuthSession.AuthenticationChanged -= OnAuthenticationChanged;
        GC.SuppressFinalize(this);
    }

    private void OnAuthenticationChanged()
    {
        _ = InvokeAsync(StateHasChanged);
    }

    private async Task SignOutAsync()
    {
        _signingOut = true;
        await AuthService.LogoutAsync();
        Navigation.NavigateTo(SubmissionsAccess.SignInPage, forceLoad: true);
    }
}
