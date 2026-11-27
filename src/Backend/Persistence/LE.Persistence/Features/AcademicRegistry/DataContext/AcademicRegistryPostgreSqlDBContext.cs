using LE.Domain.Shared.Contracts.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace LE.Persistence.Features.AcademicRegistry.DataContext;

/// <summary>
/// Derived DbContext used exclusively for generating and routing PostgreSQL migrations.
/// </summary>
public class AcademicRegistryPostgreSqlDBContext : AcademicRegistryDBContext
{
    public AcademicRegistryPostgreSqlDBContext(
        DbContextOptions<AcademicRegistryPostgreSqlDBContext> options,
        TimeProvider timeProvider,
        ICurrentTenantProvider tenantProvider,
        ICurrentActorProvider actorProvider,
        ILogger<AcademicRegistryDBContext>? logger = null)
        : base(options, timeProvider, tenantProvider, actorProvider, logger)
    {
    }
}
