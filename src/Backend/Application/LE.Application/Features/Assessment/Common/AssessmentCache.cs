using LE.Application.Utilities;

namespace LE.Application.Features.Assessment.Common;

public static class AssessmentCache
{
    public const string Group = "assessment";

    public static IReadOnlyList<string> Invalidation { get; } = [CacheKeys.GroupVersion(Group)];
}
