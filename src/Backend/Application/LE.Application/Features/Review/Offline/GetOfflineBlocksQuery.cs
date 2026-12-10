using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Review.Offline.Dtos;
using MediatR;

namespace LE.Application.Features.Review.Offline;

/// <summary>Lecturers blocked from offline marking.</summary>
public sealed record GetOfflineBlocksQuery : IRequest<AppResponse<IReadOnlyList<OfflineBlockResponse>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "The block list decides access and is read live.";
}
