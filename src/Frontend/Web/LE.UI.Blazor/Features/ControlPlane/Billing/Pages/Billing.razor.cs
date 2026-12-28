using LE.UI.Blazor.Features.IAM.Users.Contracts.Interfaces;
using Microsoft.AspNetCore.Components;

namespace LE.UI.Blazor.Features.ControlPlane.Billing.Pages;

public partial class Billing
{
    [Inject]
    private IAuthSession Session { get; set; } = default!;
}
