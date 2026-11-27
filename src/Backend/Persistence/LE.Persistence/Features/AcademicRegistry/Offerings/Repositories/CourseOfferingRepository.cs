using System.Buffers.Binary;
using System.Security.Cryptography;
using System.Text;
using LE.Domain.Features.AcademicRegistry.Offerings.Contracts.Repositories;
using LE.Domain.Features.AcademicRegistry.Offerings.Entities;
using LE.Domain.Shared;
using LE.Persistence.Common.Repositories;
using LE.Persistence.Features.AcademicRegistry.DataContext;
using Microsoft.EntityFrameworkCore;

namespace LE.Persistence.Features.AcademicRegistry.Offerings.Repositories;

public sealed class CourseOfferingRepository(AcademicRegistryDBContext dbContext)
    : Repository<CourseOffering>(dbContext), ICourseOfferingRepository
{
    public async Task<CourseOffering?> FindWithLecturersAsync(Guid offeringId, CancellationToken cancellationToken)
    {
        return await dbContext.CourseOfferings
            .Include(offering => offering.Lecturers)
            .FirstOrDefaultAsync(offering => offering.Id == offeringId, cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task LockAsync(Guid offeringId, CancellationToken cancellationToken)
    {
        if (!dbContext.Database.IsNpgsql())
        {
            return;
        }

        var resource = $"{ProductIdentity.Prefix}:Roster:{dbContext.CurrentTenantId:D}:{offeringId:D}";
        var lockKey = BinaryPrimitives.ReadInt64LittleEndian(SHA256.HashData(Encoding.UTF8.GetBytes(resource)));
        await dbContext.Database.ExecuteSqlInterpolatedAsync($"SELECT pg_advisory_xact_lock({lockKey})", cancellationToken)
            .ConfigureAwait(false);
    }
}
