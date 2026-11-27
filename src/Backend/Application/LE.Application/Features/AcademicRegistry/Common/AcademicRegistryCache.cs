using LE.Application.Utilities;

namespace LE.Application.Features.AcademicRegistry.Common;

/// <summary>Tenant-aware cache group shared by registry queries; every registry write bumps its version.</summary>
public static class AcademicRegistryCache
{
    public const string Group = "academic-registry";

    public static IReadOnlyList<string> Invalidation { get; } = [CacheKeys.GroupVersion(Group)];
}
