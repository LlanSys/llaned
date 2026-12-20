namespace LE.Application.Features.Grading.Contracts;

/// <summary>
/// Asks the caller whether one more model call for the same script stays within the cost limits. The caller gets what
/// the script has cost so far and the estimate for the extra call, and reserves that estimate when it says yes.
/// </summary>
public delegate Task<bool> FollowUpApproval(decimal spentUsd, decimal estimateUsd, CancellationToken cancellationToken);
