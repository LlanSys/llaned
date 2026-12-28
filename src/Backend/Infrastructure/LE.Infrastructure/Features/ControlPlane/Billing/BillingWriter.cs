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
            ChangedByName = name.Length > 0 ? name : "Platform staff"
        }, cancellationToken).ConfigureAwait(false);

        try
        {
            await work.CompleteAsync(cancellationToken).ConfigureAwait(false);
            return AppResponses.Success(result);
        }
        catch (DbUpdateException exception) when (exception is DbUpdateConcurrencyException || IsDuplicate(exception))
        {
            return AppResponses.Failure<T>("Someone else changed this at the same time. Reload and try again.");
        }
    }

    internal static bool IsDuplicate(DbUpdateException exception)
    {
        return exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };
    }
}
