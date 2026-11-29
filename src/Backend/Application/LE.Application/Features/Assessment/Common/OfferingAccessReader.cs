using LE.Application.Features.AcademicRegistry.Offerings;
using LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;
using MediatR;

namespace LE.Application.Features.Assessment.Common;

/// <summary>Reads offering access through the named AcademicRegistry operation; never through its persistence.</summary>
internal static class OfferingAccessReader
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
}
