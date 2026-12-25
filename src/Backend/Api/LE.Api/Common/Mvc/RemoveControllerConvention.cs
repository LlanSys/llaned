using Microsoft.AspNetCore.Mvc.ApplicationModels;

namespace LE.Api.Common.Mvc;

/// <summary>
/// Removes a controller at startup, so its routes do not exist: every call gets a plain 404, signed in or not.
/// </summary>
internal sealed class RemoveControllerConvention(Type controllerType) : IApplicationModelConvention
{
    public void Apply(ApplicationModel application)
    {
        ArgumentNullException.ThrowIfNull(application);

        foreach (var controller in application.Controllers.Where(item => item.ControllerType.AsType() == controllerType).ToArray())
        {
            application.Controllers.Remove(controller);
        }
    }
}
