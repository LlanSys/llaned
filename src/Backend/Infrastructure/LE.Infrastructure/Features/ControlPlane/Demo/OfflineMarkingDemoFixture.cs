using LE.Application.Features.ControlPlane.Demo;
using LE.Application.Features.Shared.OrgSettings.QueryHandlers;
using LE.Application.Features.Shared.OrgSettings.SaveCatalogSetting;
using LE.Domain.Shared.Contracts.Common;
using LE.SharedKernel.Features.ControlPlane.Demo;
using LE.SharedKernel.Features.Review.Offline;
using MediatR;

namespace LE.Infrastructure.Features.ControlPlane.Demo;

/// <summary>The demo workspace shows offline marking, which is off for every other workspace until it is turned on.</summary>
internal sealed class OfflineMarkingDemoFixture(ISender sender, ICurrentTenantProvider tenant) : IDemoFixture
{
    public int Version => 1;

    public async Task ResetAsync(CancellationToken cancellationToken)
    {
        if (tenant.TenantId != DemoWorkspace.TenantId)
        {
            throw new InvalidOperationException("Demo fixtures cannot target a customer workspace.");
        }

        var settings = (await sender.Send(new GetCatalogOrgSettingsQuery(), cancellationToken).ConfigureAwait(false)).Data ?? [];
        var current = settings.FirstOrDefault(setting => string.Equals(setting.Definition.Key, OfflineMarking.SettingKey, StringComparison.Ordinal));

        if (current is null || string.Equals(current.Value, OfflineMarking.SettingOn, StringComparison.Ordinal))
        {
            return;
        }

        var saved = await sender.Send(new SaveCatalogOrgSettingCommand(OfflineMarking.SettingKey, OfflineMarking.SettingOn, current.Revision, false,
            ICurrentActorProvider.SystemActor), cancellationToken).ConfigureAwait(false);

        if (!saved.IsSuccess)
        {
            throw new InvalidOperationException("The demo workspace could not turn on offline marking.");
        }
    }
}
