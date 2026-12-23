using LE.UI.Blazor.Features.Shared.OrgSettings;
using LE.SharedKernel.Features.ControlPlane;
using LE.SharedKernel.Features.IAM.Menus;
using LE.UI.Blazor.Client;
using LE.UI.Blazor.Components;
using LE.UI.Blazor.Components.Security;
using LE.UI.Rcl.Shared.Layout;
using Microsoft.AspNetCore.Components.Authorization;
using LE.UI.Blazor.Configuration;
using LE.UI.Blazor.Features.IAM.Users.Contracts.Implementations;
using LE.UI.Blazor.Features.IAM.Users.Contracts.Interfaces;
using LE.UI.Blazor.Features.IAM.Users.Implementations;
using LE.UI.Blazor.Features.Shared.BackendApi.Contracts.Implementations;
using LE.UI.Blazor.Features.Shared.BackendApi.Contracts.Interfaces;
using LE.UI.Blazor.Features.Shared.Lookups.Contracts.Implementations;
using LE.UI.Blazor.Features.Shared.Messaging;
using LE.UI.Blazor.Features.ControlPlane.Tenants.Contracts;
using LE.UI.Blazor.Features.ControlPlane.Tenants.Implementations;
using LE.UI.Blazor.Features.IAM.ExternalSignIn.Contracts.Implementations;
using LE.UI.Blazor.Features.IAM.ExternalSignIn.Contracts.Interfaces;
using LE.UI.Blazor.Features.ControlPlane.Auditing.Contracts;
using LE.UI.Blazor.Features.ControlPlane.Auditing.Implementations;
using LE.UI.Blazor.Features.ControlPlane.Stamps.Contracts;
using LE.UI.Blazor.Features.ControlPlane.Stamps.Implementations;
using LE.UI.Blazor.Features.Shared.Payments.Contracts.Implementations;
using LE.UI.Blazor.Features.Shared.Lookups.Contracts.Interfaces;
using LE.UI.Blazor.Features.Shared.Payments.Contracts.Interfaces;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Options;
using MudBlazor;
using MudBlazor.Services;
using System.Globalization;
using Microsoft.AspNetCore.Components.Server.ProtectedBrowserStorage;
using LE.SharedKernel.Features.ControlPlane.Modules;
using LE.UI.Blazor.Features.IAM.Users.State;
using LE.UI.Blazor.Features.Shared.OrgSettings.Contracts;
using LE.UI.Blazor.Features.Shared.OrgSettings.Implementations;
using LE.UI.Blazor.Features.AcademicRegistry.Common;
using LE.UI.Blazor.Features.AcademicRegistry.Offerings.Implementations;
using LE.UI.Blazor.Features.AcademicRegistry.Rosters.Implementations;
using LE.UI.Blazor.Features.AcademicRegistry.Structure.Implementations;
using LE.UI.Blazor.Features.AcademicRegistry.Terms.Implementations;
using LE.UI.Rcl.Features.AcademicRegistry.Common.Services;
using LE.UI.Blazor.Features.Assessment.Exams.Implementations;
using LE.UI.Rcl.Features.Assessment.Exams.Services;
using LE.UI.Blazor.Features.Intake.Batches.Implementations;
using LE.UI.Rcl.Features.Intake.Batches.Services;
using LE.UI.Blazor.Features.Grading.Runs.Implementations;
using LE.UI.Blazor.Features.Review.Common.Implementations;
using LE.UI.Blazor.Features.Review.Offline;
using LE.UI.Blazor.Features.Review.Offline.Implementations;
using LE.UI.Blazor.Features.Reporting.Common.Implementations;
using LE.UI.Blazor.Features.Submissions.Windows.Implementations;
using LE.UI.Rcl.Features.Submissions.Windows.Services;
using LE.UI.Rcl.Features.Grading.Runs.Services;
using LE.UI.Rcl.Features.Review.Common.Services;
using LE.UI.Rcl.Features.Review.SecondMarkings.Services;
using LE.UI.Blazor.Features.Review.SecondMarkings;
using LE.UI.Rcl.Features.Review.Offline.Services;
using LE.UI.Rcl.Features.Reporting.Common.Services;
using LE.UI.Rcl.Features.AcademicRegistry.Offerings.Services;
using LE.UI.Rcl.Features.AcademicRegistry.Rosters.Services;
using LE.UI.Rcl.Features.AcademicRegistry.Structure.Services;
using LE.UI.Rcl.Features.AcademicRegistry.Terms.Services;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddSingleton(TimeProvider.System);
ConfigurePlatformAssignedPort(builder.WebHost);

UserMessageSanitizer.IsDevelopment = builder.Environment.IsDevelopment();

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents(options =>
    {
        options.DetailedErrors = builder.Environment.IsDevelopment()
            && builder.Configuration.GetValue("DetailedErrors", false);
    })
    .AddInteractiveWebAssemblyComponents();

ConfigureDataProtection(builder.Services, builder.Configuration);

builder.Services.AddMudServices();

builder.Services.AddAuthorizationCore(options =>
{
    foreach (var path in DeployedModuleManifest.Pages.Keys)
    {
        options.AddPolicy("Page:" + path, policy => policy.RequireAuthenticatedUser().RequireClaim("page", path)
            .RequireAssertion(context => AdministrationPageAccess.CanOpen(path,
                context.User.FindAll("permission").Select(claim => claim.Value))));
    }

    foreach (var module in new[] { "core", "iam", "payments", "showcase", "academic-registry", "assessment", "intake", "grading", "review", "reporting", "submissions" })
    {
        options.AddPolicy("Module." + module, policy => policy.RequireAuthenticatedUser().RequireClaim("module", module));
    }

    options.AddPolicy("ControlPlane.Access", policy => policy
        .RequireAuthenticatedUser()
        .RequireAssertion(context => PlatformAccess.CanOpenControlPanel(context.User) && PlatformAccess.HasMfa(context.User)));

    foreach (var permission in PlatformPermissions.All)
    {
        options.AddPolicy(permission, policy => policy.RequireAuthenticatedUser()
            .RequireAssertion(context => PlatformAccess.Can(context.User, permission) && PlatformAccess.HasMfa(context.User)));
    }
});
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddScoped<ProtectedSessionStorage>();
builder.Services.AddScoped<AuthenticationStateProvider, CustomAuthenticationStateProvider>();
builder.Services
    .AddOptions<BackendApiSettings>()
    .Bind(builder.Configuration.GetSection(BackendApiSettings.SectionName))
    .ValidateDataAnnotations()
    .Validate(settings => Uri.TryCreate(settings.BaseUrl, UriKind.Absolute, out _), "Backend API base URL must be absolute.")
    .ValidateOnStart();

builder.Services
    .AddOptions<SessionLifecycleSettings>()
    .Bind(builder.Configuration.GetSection(SessionLifecycleSettings.SectionName))
    .ValidateDataAnnotations()
    .Validate(
        settings => settings.WarningBeforeTimeoutMinutes < settings.IdleTimeoutMinutes,
        "Session lifecycle warning must happen before the idle timeout.")
    .Validate(
        settings => settings.KeepAliveIntervalMinutes < settings.IdleTimeoutMinutes,
        "Session lifecycle keep-alive interval must be shorter than the idle timeout.")
    .ValidateOnStart();

// Protected browser storage is the durable browser source. The scoped server
// store only bridges periods where JS interop is unavailable within a circuit.
builder.Services.AddScoped<WorkspaceSelection>();
builder.Services.AddScoped<FrontendTenantContext>();
builder.Services.AddScoped<ITokenStorage, TokenStorage>();
builder.Services.AddScoped<IServerTokenStore, ServerTokenStore>();

builder.Services.AddScoped<IAuthSession, AuthSession>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<PasswordRecoveryState>();
builder.Services.AddScoped<IIamAdminService, IamAdminService>();
builder.Services.AddScoped<ILookupService, LookupService>();
builder.Services.AddScoped<IPaymentCheckoutService, PaymentCheckoutService>();
builder.Services.AddScoped<IOrgSettingsService, OrgSettingsService>();
builder.Services.AddScoped<AcademicRegistryEndpoints>();
builder.Services.AddScoped<IAcademicAccess, AcademicAccess>();
builder.Services.AddScoped<IAcademicUserDirectory, AcademicUserDirectory>();
builder.Services.AddScoped<IAcademicPresentation, AcademicPresentation>();
builder.Services.AddScoped<IExamsClient, ExamsClient>();
builder.Services.AddScoped<IIntakeClient, IntakeClient>();
builder.Services.AddScoped<IGradingClient, GradingClient>();
builder.Services.AddScoped<IReviewClient, ReviewClient>();
builder.Services.AddScoped<ISecondMarkingClient, SecondMarkingClient>();
builder.Services.AddScoped<IOfflineCheckoutsClient, OfflineCheckoutsClient>();
builder.Services.AddScoped<IReportingClient, ReportingClient>();
builder.Services.AddScoped<IStudentSubmissionsClient, StudentSubmissionsClient>();
builder.Services.AddScoped<IAcademicStructureClient, AcademicStructureClient>();
builder.Services.AddScoped<IAcademicTermsClient, AcademicTermsClient>();
builder.Services.AddScoped<ICourseOfferingsClient, CourseOfferingsClient>();
builder.Services.AddScoped<IRosterClient, RosterClient>();
builder.Services.AddScoped<PresentationPreferences>();
builder.Services.AddSingleton<IAuthenticatorQrCodeService, AuthenticatorQrCodeService>();
builder.Services.AddScoped<ITenantService, TenantService>();
builder.Services.AddScoped<ISignInBindingService, SignInBindingService>();
builder.Services.AddScoped<IAuditService, AuditService>();
builder.Services.AddScoped<IDeploymentStampService, DeploymentStampService>();
var httpClientBuilder = builder.Services.AddHttpClient<IBackendApiClient, BackendApiClient>((serviceProvider, client) =>
{
    var settings = serviceProvider.GetRequiredService<IOptions<BackendApiSettings>>().Value;
    client.BaseAddress = new Uri(settings.BaseUrl);
    client.Timeout = TimeSpan.FromSeconds(30);
});

// The offline marking app's device calls pass through this host to the API (Features/Review/Offline).
var offlineClientBuilder = builder.Services.AddHttpClient(OfflineMarkingApiForwarder.ClientName, (serviceProvider, client) =>
{
    var settings = serviceProvider.GetRequiredService<IOptions<BackendApiSettings>>().Value;
    client.BaseAddress = new Uri(settings.BaseUrl);
    client.Timeout = TimeSpan.FromSeconds(60);
});

if (builder.Environment.IsDevelopment())
{
    httpClientBuilder.ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
    {
        ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
    });

    offlineClientBuilder.ConfigurePrimaryHttpMessageHandler(() => new HttpClientHandler
    {
        ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator
    });
}

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseAntiforgery();

app.MapStaticAssets();
app.MapOfflineMarkingApi();
// The HTTP endpoint serves the interactive shell. Native AuthorizeRouteView evaluates
// the restored API identity inside the circuit; all data stays behind authorized APIs.
// /marking is the offline-capable WebAssembly area (LE.UI.Blazor.Client); App.razor picks its router by path.
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode()
    .AddInteractiveWebAssemblyRenderMode()
    .AddAdditionalAssemblies(typeof(MarkingRoutes).Assembly, typeof(MarkingLayout).Assembly)
    .AllowAnonymous();

app.Run();

static void ConfigureDataProtection(IServiceCollection services, IConfiguration configuration)
{
    services.AddOptions<DataProtectionSettings>()
        .Bind(configuration.GetSection(DataProtectionSettings.SectionName))
        .Validate(
            settings => !string.IsNullOrWhiteSpace(settings.ApplicationName),
            "DataProtection:ApplicationName is required and must remain stable after protected data has been issued.")
        .ValidateOnStart();

    var settings = configuration
        .GetSection(DataProtectionSettings.SectionName)
        .Get<DataProtectionSettings>();

    var applicationName = string.IsNullOrWhiteSpace(settings?.ApplicationName)
        ? "LlanEd"
        : settings.ApplicationName.Trim();

    var dataProtectionBuilder = services.AddDataProtection()
        .SetApplicationName(applicationName);

    if (string.IsNullOrWhiteSpace(settings?.KeysPath))
    {
        return;
    }

    Directory.CreateDirectory(settings.KeysPath);
    dataProtectionBuilder.PersistKeysToFileSystem(new DirectoryInfo(settings.KeysPath));
}

static void ConfigurePlatformAssignedPort(ConfigureWebHostBuilder webHost)
{
    var port = Environment.GetEnvironmentVariable("PORT");

    if (string.IsNullOrWhiteSpace(port))
    {
        return;
    }

    if (!int.TryParse(port, NumberStyles.Integer, CultureInfo.InvariantCulture, out var parsedPort) ||
        parsedPort <= 0)
    {
        throw new InvalidOperationException("The PORT environment variable must be a positive integer.");
    }

    webHost.UseUrls($"http://+:{parsedPort}");
}
