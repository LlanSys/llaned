using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Review.Offline.Dtos;
using MediatR;

namespace LE.Application.Features.Review.Offline;

/// <summary>
/// A device reports that five wrong PINs deleted everything it held. Anonymous: the wipe report key is the proof, and all
/// it can do is end that device's own copies.
/// </summary>
public sealed record ReportOfflineWipeCommand(OfflineWipeReportRequest Request)
    : IRequest<AppResponse<OfflineWipeReportResponse>>, INoCacheInvalidation;
