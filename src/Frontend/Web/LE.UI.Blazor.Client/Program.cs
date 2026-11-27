using System.Globalization;
using Microsoft.AspNetCore.Components.WebAssembly.Hosting;
using MudBlazor.Services;

var builder = WebAssemblyHostBuilder.CreateDefault(args);

// The WebAssembly runtime is per browser, so a default culture here is not shared across workspaces.
// Day-first dates match the server host's default regional format (en-GB) until workspace settings reach this area.
CultureInfo.DefaultThreadCurrentCulture = CultureInfo.GetCultureInfo("en-GB");
CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo("en-GB");

builder.Services.AddMudServices();

await builder.Build().RunAsync();
