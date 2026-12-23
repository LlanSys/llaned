using LE.Application.Features.Review.Common;
using LE.Application.Features.Shared.OrgSettings.QueryHandlers;
using LE.Domain.Features.Review.Batches.Entities;
using LE.Domain.Features.Review.Contracts;
using LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;
using LE.SharedKernel.Features.Review.Offline;
using MediatR;

namespace LE.Application.Features.Review.Offline;

/// <summary>
/// Whether a lecturer may hold a batch offline right now: the institution allows it, they are not blocked, their account is
/// active, they hold review.mark, they are the offering's Lead or Assistant, and the batch's marks can still change.
/// Checked when a copy is taken and on every device call, so access ends without waiting for an event. One instance
/// serves one request and reads each shared fact once.
/// </summary>
internal sealed class OfflineEligibility(IReviewUnitOfWork unit, ISender sender, ReviewActor actor, bool accountActive)
{
    public const string TurnedOff = "Offline marking is turned off for your institution.";
    public const string Blocked = "You are not allowed to mark offline. Ask your Review administrator.";
    public const string Inactive = "Your account is no longer active.";
    public const string NoPermission = "You no longer have permission to mark reviews.";
    public const string NotOnOffering = "You are no longer the lead or assistant lecturer on this course.";
    public const string Locked = "This batch was submitted or is final, so its marks can no longer change.";
    public const string SecondMarker = "You are a second or third marker for this exam. Second marking is online only.";
    public const string Gone = "This batch is no longer available.";

    private readonly Dictionary<Guid, OfferingAccessResponse?> _offerings = [];
    private bool? _enabled;
    private bool? _blocked;

    public static async Task<bool> IsTurnedOnAsync(ISender sender, CancellationToken cancellationToken)
    {
        var settings = (await sender.Send(new GetCatalogOrgSettingsQuery(), cancellationToken).ConfigureAwait(false)).Data ?? [];
        var value = settings.FirstOrDefault(setting => string.Equals(setting.Definition.Key, OfflineMarking.SettingKey, StringComparison.Ordinal))?.Value;
        return string.Equals(value, OfflineMarking.SettingOn, StringComparison.Ordinal);
    }

    /// <summary>Why the lecturer may not hold <paramref name="review"/> offline now, or null when they may.</summary>
    public async Task<string?> RefusalAsync(BatchReview? review, CancellationToken cancellationToken)
    {
        _enabled ??= await IsTurnedOnAsync(sender, cancellationToken).ConfigureAwait(false);

        if (!_enabled.Value)
        {
            return TurnedOff;
        }

        _blocked ??= await unit.OfflineBlocks.AnyAsync(block => block.UserId == actor.UserId, cancellationToken).ConfigureAwait(false);

        if (_blocked.Value)
        {
            return Blocked;
        }

        if (!accountActive)
        {
            return Inactive;
        }

        if (!actor.CanMark)
        {
            return NoPermission;
        }

        if (review is null)
        {
            return Gone;
        }

        if (!_offerings.TryGetValue(review.CourseOfferingId, out var offering))
        {
            offering = await ReviewViews.OfferingAsync(sender, review.CourseOfferingId, actor, cancellationToken).ConfigureAwait(false);
            _offerings[review.CourseOfferingId] = offering;
        }

        // Only the people who mark the course: review.manage-all does not stand in for the role here.
        if (offering?.LecturerRole is not ("Lead" or "Assistant"))
        {
            return NotOnOffering;
        }

        // Second marking is online only, and a copy would hold the first marks.
        if (review.IsSecondMarker(actor.UserId) || review.IsThirdMarker(actor.UserId))
        {
            return SecondMarker;
        }

        return review.CanEditMarks ? null : Locked;
    }
}
