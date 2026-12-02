namespace LE.Application.Features.Intake.Contracts;

/// <summary>
/// Closes student submission windows whose deadline plus grace has passed: submitted when anything was uploaded
/// (grading then starts once every script is ready), Closed when nothing was.
/// </summary>
public interface ISubmissionWindowCloser
{
    Task<int> CloseDueAsync(CancellationToken cancellationToken);

    Task<int> CloseTenantAsync(Guid tenantId, CancellationToken cancellationToken);
}
