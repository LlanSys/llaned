using LE.Domain.Shared.Contracts.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace LE.Persistence.Features.Grading.DataContext;

/// <summary>
/// Derived DbContext used exclusively for generating and routing PostgreSQL migrations.
/// </summary>
public class GradingPostgreSqlDBContext : GradingDBContext
{
    public GradingPostgreSqlDBContext(
        DbContextOptions<GradingPostgreSqlDBContext> options,
        TimeProvider timeProvider,
        ICurrentTenantProvider tenantProvider,
        ICurrentActorProvider actorProvider,
        ILogger<GradingDBContext>? logger = null)
        : base(options, timeProvider, tenantProvider, actorProvider, logger)
    {
    }
}
