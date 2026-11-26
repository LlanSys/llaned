using LE.Api.Middleware;

namespace LE.Api.Extensions;

internal static class MiddlwareExtensions
{
    public static IApplicationBuilder UsePostAuthMiddleware(this IApplicationBuilder builder)
    {
        return builder
            .UseMiddleware<SessionValidationMiddleware>()
            .UseMiddleware<AdministratorSetupMiddleware>()
            .UseMiddleware<MfaEnrollmentMiddleware>();
    }
}
