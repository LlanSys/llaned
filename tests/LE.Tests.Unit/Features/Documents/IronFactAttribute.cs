namespace LE.Tests.Unit.Features.Documents;

/// <summary>A test that needs a real Iron key, given in the LLANED_IRON_LICENSE_KEY environment variable. Skipped without one.</summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class IronFactAttribute : FactAttribute
{
    public IronFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Key))
        {
            Skip = "Set LLANED_IRON_LICENSE_KEY to run.";
        }
    }

    public static string Key => Environment.GetEnvironmentVariable("LLANED_IRON_LICENSE_KEY") ?? string.Empty;
}
