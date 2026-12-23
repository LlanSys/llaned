using LE.Domain.Features.Shared.OrgSettings.Contracts.Repositories;
using LE.Domain.Features.Shared.OrgSettings.Entities;
using LE.Domain.Shared;
using LE.Persistence.Common.Repositories;
using LE.Persistence.Features.Shared.DataContext;
using Microsoft.EntityFrameworkCore;
using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;

namespace LE.Persistence.Features.Shared.OrgSettings.Repositories;

public class OrgSettingRepository(SharedDBContext dbContext)
    : Repository<OrgSetting>(dbContext), IOrgSettingRepository
{
    public async Task LockSettingAsync(string key, CancellationToken cancellationToken)
    {
        var resource = $"{ProductIdentity.Prefix}:OrgSetting:{dbContext.CurrentTenantId:D}:{key}";

        if (dbContext.Database.IsNpgsql())
        {
            var lockKey = BinaryPrimitives.ReadInt64LittleEndian(SHA256.HashData(Encoding.UTF8.GetBytes(resource)));
            await dbContext.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({lockKey})", cancellationToken).ConfigureAwait(false);
        }
    }

    public async Task RecordChangeAsync(OrgSettingChange change, CancellationToken cancellationToken)
    {
        await dbContext.OrgSettingChanges.AddAsync(change, cancellationToken).ConfigureAwait(false);
    }

    public Task<int> CountChangesAsync(CancellationToken cancellationToken)
    {
        return dbContext.OrgSettingChanges.CountAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<OrgSettingChange>> GetChangesAsync(int skip, int take, CancellationToken cancellationToken)
    {
        return await dbContext.OrgSettingChanges.AsNoTracking().OrderByDescending(change => change.CreatedAt)
            .ThenByDescending(change => change.Id).Skip(skip).Take(take).ToListAsync(cancellationToken).ConfigureAwait(false);
    }
}
