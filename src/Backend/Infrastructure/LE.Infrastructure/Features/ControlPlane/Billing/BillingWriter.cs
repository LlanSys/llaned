using LE.Domain.Features.ControlPlane.Billing.Entities;
using LE.Domain.Features.ControlPlane.Contracts;
using LE.Domain.Features.IAM.Users.Entities;
using LE.Domain.Shared.Contracts.Common;
using LE.SharedKernel.Dtos.Common;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace LE.Infrastructure.Features.ControlPlane.Billing;

/// <summary>Saves a billing change together with who made it, when and why.</summary>
internal sealed class BillingWriter(IControlPlaneUnitOfWork work, ICurrentActorProvider actor, UserManager<AppUser> users, TimeProvider clock)
{
    private const int SummaryLength = 500;

    public DateTimeOffset Now { get; } = clock.GetUtcNow();

    public string ActorId => actor.ActorId;

    /// <summary>
    /// Saves everything changed so far and the history row in one transaction. An account passed as <paramref name="account"/>
    /// also gets a new version, so two people changing its workspaces, plans or terms at once cannot both succeed.
    /// </summary>
    public async Task<AppResponse<T>> SaveAsync<T>(
        T result,
        string summary,
        string reason,
        CancellationToken cancellationToken,
        BillingAccount? account = null,
        bool showsCosts = false)
    {
        return await TrySaveAsync(summary, reason, cancellationToken, account, showsCosts).ConfigureAwait(false)
            ? AppResponses.Success(result)
            : AppResponses.Failure<T>("Someone else changed this at the same time. Reload and try again.");
    }

    /// <summary>As <see cref="SaveAsync"/>, but false when someone else's change got there first, for callers that start again.</summary>
    public async Task<bool> TrySaveAsync(string summary, string reason, CancellationToken cancellationToken, BillingAccount? account = null, bool showsCosts = false)
    {
        account?.UpdatedAt = Now;
        var user = await users.FindByIdAsync(actor.ActorId).ConfigureAwait(false);
        var name = $"{user?.FirstName} {user?.LastName}".Trim();

        await work.BillingChanges.CreateAsync(new BillingChange
        {
            BillingAccountId = account?.Id,
            Summary = summary.Length > SummaryLength ? summary[..SummaryLength] : summary,
            Reason = reason.Trim(),
            ShowsCosts = showsCosts,
            ChangedAt = Now,
            ChangedBy = actor.ActorId,
            ChangedByName = name.Length > 0 ? name : string.Equals(actor.ActorId, ICurrentActorProvider.SystemActor, StringComparison.Ordinal) ? "LlanEd" : "Platform staff"
        }, cancellationToken).ConfigureAwait(false);

        try
        {
            await work.CompleteAsync(cancellationToken).ConfigureAwait(false);
            return true;
        }
        catch (Exception exception) when (IsConflict(exception))
        {
            return false;
        }
    }

    /// <summary>
    /// True when someone else's change got there first. PostgreSQL reports that as a duplicate key, or as a deadlock when both
    /// sides add several rows, and EF Core wraps the deadlock once more because it counts as a passing fault.
    /// </summary>
    internal static bool IsConflict(Exception exception)
    {
        for (var current = exception; current is not null; current = current.InnerException)
        {
            if (current is DbUpdateConcurrencyException or PostgresException { SqlState: PostgresErrorCodes.UniqueViolation or PostgresErrorCodes.DeadlockDetected })
            {
                return true;
            }
        }

        return false;
    }
}
