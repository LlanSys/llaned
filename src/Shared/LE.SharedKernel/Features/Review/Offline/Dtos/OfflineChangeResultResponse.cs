using LE.SharedKernel.Features.Review.Scripts.Dtos;

namespace LE.SharedKernel.Features.Review.Offline.Dtos;

/// <summary>
/// What happened to one change: Applied, AlreadyApplied, Conflict or Refused. Script is the server's current script
/// after an applied change and on a conflict, so the device can show both versions. Message says why a change was refused.
/// </summary>
public sealed record OfflineChangeResultResponse(
    string IdempotencyKey,
    Guid CheckoutId,
    Guid ScriptId,
    string Outcome,
    string? Message,
    string? ScriptRowVersion,
    ReviewScriptDetailResponse? Script);
