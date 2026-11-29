using LE.Application.Utilities;

namespace LE.Application.Features.Intake.Common;

public static class IntakeCache
{
    public const string Group = "intake";

    public static IReadOnlyList<string> Invalidation { get; } = [CacheKeys.GroupVersion(Group)];
}
