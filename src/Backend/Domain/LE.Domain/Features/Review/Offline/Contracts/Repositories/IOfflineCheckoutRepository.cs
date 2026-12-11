using System.Linq.Expressions;
using LE.Domain.Features.Review.Offline.Entities;
using LE.Domain.Shared.Contracts.Repositories;

namespace LE.Domain.Features.Review.Offline.Contracts.Repositories;

public interface IOfflineCheckoutRepository : IRepository<OfflineCheckout>
{
    /// <summary>Loads the tracked checkouts that match, for changing them.</summary>
    Task<IReadOnlyList<OfflineCheckout>> LoadAsync(Expression<Func<OfflineCheckout, bool>> match, CancellationToken cancellationToken);
}
