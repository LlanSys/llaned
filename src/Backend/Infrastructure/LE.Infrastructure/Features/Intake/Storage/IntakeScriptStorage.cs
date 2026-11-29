using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Intake.Contracts;
using LE.Infrastructure.Configuration;
using LE.Infrastructure.Contracts.Implementations.Common.Storage;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace LE.Infrastructure.Features.Intake.Storage;

/// <summary>Script originals and page images in the provider chosen by IntakeScripts:Provider.</summary>
internal sealed class IntakeScriptStorage(IOptions<IntakeScriptSettings> options, IHostEnvironment environment) : IIntakeScriptStorage
{
    private readonly Lazy<IObjectStorage> _inner = new(() => Create(options.Value, environment));

    public Task SaveAsync(string key, Stream content, string contentType, CancellationToken cancellationToken)
    {
        return _inner.Value.SaveAsync(key, content, contentType, cancellationToken);
    }

    public Task<Stream?> OpenAsync(string key, CancellationToken cancellationToken)
    {
        return _inner.Value.OpenAsync(key, cancellationToken);
    }

    public Task DeleteAsync(string key, CancellationToken cancellationToken)
    {
        return _inner.Value.DeleteAsync(key, cancellationToken);
    }

    internal static ObjectStorageProvider Provider(IntakeScriptSettings settings)
    {
        return Enum.TryParse<ObjectStorageProvider>(settings.Provider, true, out var provider) && Enum.IsDefined(provider)
            ? provider
            : throw new InvalidOperationException($"IntakeScripts:Provider '{settings.Provider}' is not supported. Supported values: Local, Azurite, AzureBlob.");
    }

    private static IObjectStorage Create(IntakeScriptSettings settings, IHostEnvironment environment)
    {
        return Provider(settings) switch
        {
            ObjectStorageProvider.Local => new LocalObjectStorage(Path.IsPathRooted(settings.LocalRootPath)
                ? settings.LocalRootPath
                : Path.Combine(environment.ContentRootPath, settings.LocalRootPath)),
            ObjectStorageProvider.Azurite when !string.IsNullOrWhiteSpace(settings.ConnectionString) =>
                new BlobObjectStorage(() => BlobObjectStorage.Azurite(settings.ConnectionString, settings.ContainerName)),
            ObjectStorageProvider.AzureBlob when Uri.TryCreate(settings.ContainerUri, UriKind.Absolute, out var uri) =>
                new BlobObjectStorage(() => BlobObjectStorage.AzureBlob(uri)),
            _ => throw new IOException("Configure IntakeScripts:ConnectionString for Azurite or IntakeScripts:ContainerUri for AzureBlob.")
        };
    }
}
