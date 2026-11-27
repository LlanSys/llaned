using System.Reflection;
using LE.Api.Common.Controllers;
using LE.Application.Features.Shared.OrgSettings.SaveCatalogSetting;
using LE.Domain.Shared.Entities;
using LE.Persistence.Features.Shared.DataContext;
using LE.SharedKernel.Features.Shared.Lookups.Dtos;
using LE.SharedKernel.Validation.Features.Shared.Lookups.Validators;
using LE.UI.Blazor.Client;
using LE.UI.Blazor.Components;
using LE.UI.Rcl.Shared.Layout;
using InfrastructureRegistration = LE.Infrastructure.Extensions.DependencyInjection;

namespace LE.Tests.Architecture;

internal static class AssemblyReferences
{
    internal static readonly Assembly Domain = typeof(BaseEntity).Assembly;
    internal static readonly Assembly Api = typeof(BaseController).Assembly;
    internal static readonly Assembly Application = typeof(SaveCatalogOrgSettingCommand).Assembly;
    internal static readonly Assembly Infrastructure = typeof(InfrastructureRegistration).Assembly;
    internal static readonly Assembly Persistence = typeof(SharedDBContext).Assembly;
    internal static readonly Assembly SharedKernel = typeof(LookupResponse).Assembly;
    internal static readonly Assembly SharedKernelValidation = typeof(GetLookupRequestValidator).Assembly;
    internal static readonly Assembly Blazor = typeof(App).Assembly;
    internal static readonly Assembly Rcl = typeof(MarkingLayout).Assembly;
    internal static readonly Assembly BlazorClient = typeof(MarkingRoutes).Assembly;

    internal static string RepoRoot => FindRepoRoot();

    private static string FindRepoRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null && !Directory.Exists(Path.Combine(directory.FullName, "src")))
        {
            directory = directory.Parent;
        }

        return directory?.FullName
            ?? throw new DirectoryNotFoundException("Could not locate repository root from architecture test output directory.");
    }
}
