using LE.Application.Utilities;

namespace LE.Application.Features.Grading.Common;

public static class GradingCache
{
    public const string Group = "grading";

    public static IReadOnlyList<string> Invalidation { get; } = [CacheKeys.GroupVersion(Group)];
}
