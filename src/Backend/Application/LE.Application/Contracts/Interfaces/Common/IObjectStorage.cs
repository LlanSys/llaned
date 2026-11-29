namespace LE.Application.Contracts.Interfaces.Common;

/// <summary>Private object storage: save, open (null when missing) and delete by key.</summary>
public interface IObjectStorage
{
    Task SaveAsync(string key, Stream content, string contentType, CancellationToken cancellationToken);

    Task<Stream?> OpenAsync(string key, CancellationToken cancellationToken);

    Task DeleteAsync(string key, CancellationToken cancellationToken);
}
