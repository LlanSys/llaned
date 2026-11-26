using LE.Domain.Features.Shared.OrgSettings.Entities;
using LE.Domain.Shared.Contracts.Repositories;

namespace LE.Domain.Features.Shared.OrgSettings.Contracts.Repositories;

public interface IOrgSettingRepository : IRepository<OrgSetting>
{
    Task LockSettingAsync(string key, CancellationToken cancellationToken);
    Task RecordChangeAsync(OrgSettingChange change, CancellationToken cancellationToken);
    Task<IReadOnlyList<OrgSettingChange>> GetChangesAsync(CancellationToken cancellationToken);
}
