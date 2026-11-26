using LE.Domain.Features.IAM.Users.Entities;
using LE.Domain.Shared.Contracts.Repositories;

namespace LE.Domain.Features.IAM.Users.Contracts.Repositories;

public interface IPasskeyChallengeRepository : IRepository<PasskeyChallenge>
{
    Task ReplaceAsync(PasskeyChallenge challenge, CancellationToken cancellationToken);
    Task<string?> ConsumeAsync(string key, DateTime utcNow, CancellationToken cancellationToken);
}
