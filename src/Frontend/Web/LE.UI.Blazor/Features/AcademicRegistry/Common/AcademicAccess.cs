using LE.UI.Blazor.Features.IAM.Users.Contracts.Interfaces;
using LE.UI.Rcl.Features.AcademicRegistry.Common.Services;

namespace LE.UI.Blazor.Features.AcademicRegistry.Common;

internal sealed class AcademicAccess(IAuthSession session) : IAcademicAccess
{
    public bool Can(string permission)
    {
        return session.HasPermission(permission);
    }
}
