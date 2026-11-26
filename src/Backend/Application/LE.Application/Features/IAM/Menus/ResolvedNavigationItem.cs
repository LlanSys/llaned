using LE.Domain.Features.IAM.Menus.Entities;
using LE.Domain.Features.ControlPlane.Modules.Entities;
using LE.Application.Features.IAM.Menus.Mappings;
using LE.SharedKernel.Features.IAM.Menus.Dtos;
namespace LE.Application.Features.IAM.Menus;
public sealed record ResolvedNavigationItem(MenuItem Menu, ModuleCatalogueEntry? Definition, bool Available, bool IsOverride, int OverrideVersion)
{
    public MenuResponse ToResponse() => Menu.ToMenuResponse() with { CatalogueKey = Definition?.Key, IsOverride = IsOverride, DefinitionVersion = Definition?.Version ?? 0, OverrideVersion = OverrideVersion };
}
