namespace LE.Application.Features.Grading.Contracts;

/// <summary>
/// Transient: retry with backoff (rate limits, 5xx, network). Access: credentials or model access are wrong; do not
/// retry. Configuration: the provider is not set up; do not retry.
/// </summary>
public enum GradingFailureKind
{
    Transient = 1,
    Access = 2,
    Configuration = 3
}
