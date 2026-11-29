namespace LE.Infrastructure.Contracts.Implementations.Common.Scanning;

/// <summary>Where a clamd daemon listens and how fresh its definitions must be.</summary>
internal sealed record ClamAvConnection(string Host, int Port, bool UseTls, int TimeoutSeconds, int MaxDefinitionsAgeHours);
