using LE.Application.Features.AcademicRegistry.Offerings;
using LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;
using LE.SharedKernel.Features.AcademicRegistry.Rosters.Dtos;
using MediatR;

namespace LE.Application.Features.Intake.Common;

/// <summary>Reads offering access and rosters through the named AcademicRegistry operations; never through its persistence.</summary>
internal static class IntakeOfferingReader
{
    public static async Task<IReadOnlyDictionary<Guid, OfferingAccessResponse>> ReadAsync(
        ISender sender,
        IReadOnlyCollection<Guid> offeringIds,
        string userId,
        CancellationToken cancellationToken)
    {
        var response = await sender.Send(new GetOfferingAccessQuery(offeringIds, userId), cancellationToken).ConfigureAwait(false);
        return (response.Data ?? []).ToDictionary(item => item.OfferingId);
    }

    public static async Task<OfferingAccessResponse?> ReadAsync(ISender sender, Guid offeringId, string userId, CancellationToken cancellationToken)
    {
        var map = await ReadAsync(sender, [offeringId], userId, cancellationToken).ConfigureAwait(false);
        return map.GetValueOrDefault(offeringId);
    }

    public static async Task<IReadOnlyList<RosterStudentResponse>> RosterAsync(ISender sender, Guid offeringId, CancellationToken cancellationToken)
    {
        var response = await sender.Send(new GetOfferingRosterQuery(offeringId), cancellationToken).ConfigureAwait(false);
        return response.Data ?? [];
    }
}
