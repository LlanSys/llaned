using System.Xml.Linq;
using FluentAssertions;

namespace LE.Tests.Architecture;

public sealed class ProjectDependencyTests
{
    public static TheoryData<string, string[]> DirectProjectGraph => new()
    {
        { "Backend/Domain/LE.Domain", [] },
        { "Shared/LE.SharedKernel", [] },
        { "Shared/LE.SharedKernel.Validation", ["Shared/LE.SharedKernel"] },
        {
            "Backend/Application/LE.Application",
            ["Backend/Domain/LE.Domain", "Shared/LE.SharedKernel", "Shared/LE.SharedKernel.Validation"]
        },
        { "Backend/Persistence/LE.Persistence", ["Backend/Domain/LE.Domain"] },
        {
            "Backend/Infrastructure/LE.Infrastructure",
            ["Backend/Application/LE.Application", "Backend/Persistence/LE.Persistence"]
        },
        {
            "Backend/Api/LE.Api",
            ["Backend/Application/LE.Application", "Backend/Infrastructure/LE.Infrastructure",
                "Backend/Persistence/LE.Persistence"]
        },
        {
            "Frontend/Web/LE.UI.Blazor",
            ["Shared/LE.SharedKernel", "Frontend/Shared/LE.UI.Rcl", "Frontend/Web/LE.UI.Blazor.Client"]
        },
        { "Frontend/Shared/LE.UI.Rcl", ["Shared/LE.SharedKernel", "Shared/LE.SharedKernel.Validation"] },
        { "Frontend/Web/LE.UI.Blazor.Client", ["Frontend/Shared/LE.UI.Rcl"] }
    };

    [Theory]
    [MemberData(nameof(DirectProjectGraph))]
    public void Project_Declares_Only_Its_Approved_Direct_References(string project, string[] approvedReferences)
    {
        var projectFile = GetProjectFile(project);
        var projectDirectory = Path.GetDirectoryName(projectFile)!;
        var references = XDocument.Load(projectFile)
            .Descendants()
            .Where(element => element.Name.LocalName == "ProjectReference")
            .Select(element => (string?)element.Attribute("Include"))
            .Where(include => include is not null)
            .SelectMany(include => include!.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            .Select(include => Path.GetFullPath(include.Replace('\\', '/'), projectDirectory))
            .ToArray();

        references.Should().BeEquivalentTo(
            approvedReferences.Select(GetProjectFile),
            because: "{0} has an explicit direct project dependency boundary", project);
    }

    private static string GetProjectFile(string project)
    {
        return Path.GetFullPath(Path.Combine(
            AssemblyReferences.RepoRoot, "src", project, Path.GetFileName(project) + ".csproj"));
    }
}
