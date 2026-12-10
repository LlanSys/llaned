using System.Linq.Expressions;
using LE.Domain.Features.Review.Offline.Contracts.Repositories;
using LE.Domain.Features.Review.Offline.Entities;
using LE.Persistence.Common.Repositories;
using LE.Persistence.Features.Review.DataContext;
using Microsoft.EntityFrameworkCore;

namespace LE.Persistence.Features.Review.Offline.Repositories;

public sealed class OfflineCheckoutRepository(ReviewDBContext dbContext) : Repository<OfflineCheckout>(dbContext), IOfflineCheckoutRepository
{
    public async Task<IReadOnlyList<OfflineCheckout>> LoadAsync(Expression<Func<OfflineCheckout, bool>> match, CancellationToken cancellationToken)
    {
        return await dbContext.OfflineCheckouts.Where(match).OrderBy(checkout => checkout.IssuedAt).ToListAsync(cancellationToken).ConfigureAwait(false);
    }
}
