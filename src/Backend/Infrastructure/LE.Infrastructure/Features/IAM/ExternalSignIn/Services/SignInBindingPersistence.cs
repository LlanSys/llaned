using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace LE.Infrastructure.Features.IAM.ExternalSignIn.Services;

internal static class SignInBindingPersistence
{
    /// <summary>True when the save hit the one-binding-per-directory unique index.</summary>
    internal static bool IsUniqueViolation(DbUpdateException exception)
    {
        return exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation };
    }
}
