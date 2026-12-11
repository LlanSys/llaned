using System.Globalization;
using LE.UI.Blazor.Client.Features.Review.Offline;
using LE.UI.Blazor.Client.Features.Shared;
using LE.UI.Rcl.Features.AcademicRegistry.Common.Services;
using LE.UI.Rcl.Features.Review.Common.Services;
using LE.UI.Rcl.Features.Review.Offline.Services;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using MudBlazor.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

// The WebAssembly runtime is per browser, so a default culture here is not shared across workspaces.
// Day-first dates match the server host's default regional format (en-GB) until workspace settings reach this area.
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.GetCultureInfo("en-GB");
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("en-GB");

builder.Services.AddMudServices();
builder.Services.AddSingleton(TimeProvider.System);

// The offline marking app reaches the API through the web host's /marking/api forwarder (same origin).
builder.Services.AddScoped(_ => new HttpClient { BaseAddress = new Uri(builder.HostEnvironment.BaseAddress) });
builder.Services.AddScoped<OfflineStore>();
builder.Services.AddScoped<OfflineDeviceApi>();
builder.Services.AddScoped<OfflineMarkingService>();
builder.Services.AddScoped<IOfflineMarking>(services => services.GetRequiredService<OfflineMarkingService>());
builder.Services.AddScoped<IReviewClient, LocalReviewClient>();
builder.Services.AddScoped<IAcademicPresentation, BrowserPresentation>();

await builder.Build().RunAsync();
