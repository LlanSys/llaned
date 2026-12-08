using System.Collections.Frozen;
namespace LE.SharedKernel.Features.ControlPlane.Modules;
// A deployment declares code bindings here. Database records can configure them but cannot create executable pages.
public static class DeployedModuleManifest
{
    public static IReadOnlySet<string> Modules { get; } = new[] { "core", "iam", "payments", "showcase", "academic-registry", "assessment", "intake", "grading", "review", "reporting", "submissions" }.ToFrozenSet(StringComparer.OrdinalIgnoreCase);
    public static IReadOnlyDictionary<string, string> Pages
    {
        get;
    } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["/tasks"] = "core",
        ["/dashboard"] = "core",
        ["/admin"] = "core",
        ["/admin/menus"] = "iam",
        ["/admin/org-settings"] = "core",
        ["/admin/support"] = "iam",
        ["/admin/sign-in"] = "iam",
        ["/admin/iam"] = "iam",
        ["/admin/access-catalog"] = "iam",
        ["/admin/settings"] = "iam",
        ["/payments"] = "payments",
        ["/features/payments"] = "payments",
        ["/overview"] = "showcase",
        ["/academic/structure"] = "academic-registry",
        ["/academic/terms"] = "academic-registry",
        ["/academic/offerings"] = "academic-registry",
        ["/academic/rosters"] = "academic-registry",
        ["/assessment/exams"] = "assessment",
        ["/intake/batches"] = "intake",
        ["/intake/exceptions"] = "intake",
        ["/grading/runs"] = "grading",
        ["/review"] = "review",
        ["/reporting/marksheets"] = "reporting",
        ["/reporting/settings"] = "reporting",
        ["/student"] = "submissions"
    }.ToFrozenDictionary(StringComparer.OrdinalIgnoreCase);
}
