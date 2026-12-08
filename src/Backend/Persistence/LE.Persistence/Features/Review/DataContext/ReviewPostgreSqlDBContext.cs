using LE.Domain.Shared.Contracts.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace LE.Persistence.Features.Review.DataContext;

/// <summary>
/// Derived DbContext used exclusively for generating and routing PostgreSQL migrations.
/// </summary>
public class ReviewPostgreSqlDBContext : ReviewDBContext
{
    public ReviewPostgreSqlDBContext(
        DbContextOptions<ReviewPostgreSqlDBContext> options,
        TimeProvider timeProvider,
        ICurrentTenantProvider tenantProvider,
        ICurrentActorProvider actorProvider,
        ILogger<ReviewDBContext>? logger = null)
        : base(options, timeProvider, tenantProvider, actorProvider, logger)
    {
    }
}
