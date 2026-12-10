using LE.Infrastructure.Configuration;
using Microsoft.Extensions.Options;

namespace LE.Infrastructure.Features.Documents;

/// <summary>Stops the API from starting with a tool it cannot use, naming the setting to change.</summary>
internal sealed class DocumentSettingsValidator(IronLicense license) : IValidateOptions<DocumentToolSettings>
{
    public ValidateOptionsResult Validate(string? name, DocumentToolSettings options)
    {
        ArgumentNullException.ThrowIfNull(options);
        var chosen = DocumentProviders.Jobs(options).Where(job => !string.IsNullOrWhiteSpace(job.Provider)).ToList();
        var failures = chosen
            .Where(job => !DocumentProviders.Is(job.Provider, job.BuiltIn) && !DocumentProviders.Is(job.Provider, job.Iron))
            .Select(job => $"{job.Setting} must be empty, {job.BuiltIn} or {job.Iron}.")
            .ToList();

        var iron = chosen.Where(job => DocumentProviders.Is(job.Provider, job.Iron)).ToList();

        if (!DocumentProviders.HasIronTools)
        {
            failures.AddRange(iron.Where(job => job.Iron is DocumentProviders.IronPdf or DocumentProviders.IronQr)
                .Select(job => $"{job.Setting} is {job.Iron}, which is not in this build. Build with IncludeIronTools=true, or leave it empty."));
        }

        if (failures.Count == 0 && iron.Count > 0 && !license.IsValid(options))
        {
            failures.Add($"{iron[0].Setting} is {iron[0].Iron}, which needs a valid key in {DocumentToolSettings.SectionName}:Iron:LicenseKey.");
        }

        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }
}
