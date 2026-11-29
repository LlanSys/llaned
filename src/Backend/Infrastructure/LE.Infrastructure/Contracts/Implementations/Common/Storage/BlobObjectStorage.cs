using Azure;
using Azure.Identity;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using LE.Application.Contracts.Interfaces.Common;

namespace LE.Infrastructure.Contracts.Implementations.Common.Storage;

/// <summary>
/// Private blob storage: Azurite through a connection string locally, Azure Blob through managed identity when
/// deployed. The container is created private and refused if it is public.
/// </summary>
internal sealed class BlobObjectStorage(Func<BlobContainerClient> factory) : IObjectStorage
{
    private readonly Lazy<BlobContainerClient> _container = new(factory);
    private bool _verified;

    public static BlobContainerClient Azurite(string connectionString, string containerName)
    {
        return new BlobContainerClient(connectionString, containerName, Options());
    }

    public static BlobContainerClient AzureBlob(Uri containerUri)
    {
        return new BlobContainerClient(containerUri, new DefaultAzureCredential(), Options());
    }

    public async Task SaveAsync(string key, Stream content, string contentType, CancellationToken cancellationToken)
    {
        var container = _container.Value;

        if (!_verified)
        {
            await container.CreateIfNotExistsAsync(PublicAccessType.None, cancellationToken: cancellationToken).ConfigureAwait(false);
            var access = await container.GetAccessPolicyAsync(cancellationToken: cancellationToken).ConfigureAwait(false);

            if (access.Value.BlobPublicAccess != PublicAccessType.None)
            {
                throw new IOException("Object storage must be private.");
            }

            _verified = true;
        }

        await container.GetBlobClient(key).UploadAsync(content, new BlobUploadOptions
        {
            HttpHeaders = new BlobHttpHeaders { ContentType = contentType, CacheControl = "no-store" }
        }, cancellationToken).ConfigureAwait(false);
    }

    public async Task<Stream?> OpenAsync(string key, CancellationToken cancellationToken)
    {
        try
        {
            var response = await _container.Value.GetBlobClient(key).DownloadStreamingAsync(cancellationToken: cancellationToken).ConfigureAwait(false);
            return response.Value.Content;
        }
        catch (RequestFailedException exception) when (exception.Status == 404)
        {
            return null;
        }
    }

    public async Task DeleteAsync(string key, CancellationToken cancellationToken)
    {
        await _container.Value.GetBlobClient(key).DeleteIfExistsAsync(DeleteSnapshotsOption.IncludeSnapshots, cancellationToken: cancellationToken)
            .ConfigureAwait(false);
    }

    private static BlobClientOptions Options()
    {
        var options = new BlobClientOptions(BlobClientOptions.ServiceVersion.V2023_11_03);
        options.Retry.MaxRetries = 2;
        options.Retry.NetworkTimeout = TimeSpan.FromSeconds(30);
        return options;
    }
}
