using LE.Domain.Features.ControlPlane.Tenants.Contracts.Repositories;
using LE.Domain.Features.ControlPlane.Tenants.Entities;
using LE.Persistence.Common;
using LE.Persistence.Common.Repositories;
using LE.Persistence.Features.ControlPlane.DataContext;
using Microsoft.EntityFrameworkCore;

namespace LE.Persistence.Features.ControlPlane.Tenants.Repositories;

public class TenantRepository(ControlPlaneDBContext context) : Repository<Tenant>(context), ITenantRepository
{
    private readonly ControlPlaneDBContext _context = context;

    public async Task<long> NextCustomerNumberAsync(CancellationToken cancellationToken)
    {
        var numbers = await _context.Database.SqlQueryRaw<long>("SELECT nextval('\"CustomerNumbers\"') AS \"Value\"").ToListAsync(cancellationToken).ConfigureAwait(false);

        return numbers.Single();
    }

    public IQueryable<Tenant> WhereDisplayNameContains(IQueryable<Tenant> query, string text) =>
        query.WhereAnyContains(_context, text, tenant => tenant.DisplayName);
}
