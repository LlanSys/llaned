namespace LE.SharedKernel.Features.AcademicRegistry;

/// <summary>Module key, workspace permissions and page paths of the academic registry.</summary>
public static class AcademicRegistryAccess
{
    public const string ModuleKey = "academic-registry";
    public const string ViewStructure = "academic-structure.view";
    public const string ManageStructure = "academic-structure.manage";
    public const string ViewOfferings = "course-offerings.view";
    public const string ManageOfferings = "course-offerings.manage";
    public const string ViewRosters = "rosters.view";
    public const string ImportRosters = "rosters.import";
    public const string StructurePage = "/academic/structure";
    public const string TermsPage = "/academic/terms";
    public const string OfferingsPage = "/academic/offerings";
    public const string RostersPage = "/academic/rosters";

    public static IReadOnlyList<string> Permissions { get; } =
    [
        ViewStructure, ManageStructure, ViewOfferings, ManageOfferings, ViewRosters, ImportRosters
    ];
}
