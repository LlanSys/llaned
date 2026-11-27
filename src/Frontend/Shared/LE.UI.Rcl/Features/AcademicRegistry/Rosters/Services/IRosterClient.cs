using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;
using LE.SharedKernel.Features.AcademicRegistry.Rosters.Dtos;

namespace LE.UI.Rcl.Features.AcademicRegistry.Rosters.Services;

public interface IRosterClient
{
    Task<AppResponse<AcademicPage<RosterEntryResponse>>> GetRosterAsync(Guid offeringId, AcademicListQuery query, CancellationToken ct = default);

    Task<AppResponse<RosterEntryResponse>> EnrollAsync(Guid offeringId, EnrollStudentRequest request, CancellationToken ct = default);

    Task<AppResponse<bool>> WithdrawAsync(Guid offeringId, Guid studentId, CancellationToken ct = default);

    Task<AppResponse<RosterImportReport>> ImportAsync(Guid offeringId, Stream content, string fileName, CancellationToken ct = default);

    Task<AppResponse<IReadOnlyList<RosterImportSummaryResponse>>> GetImportsAsync(Guid offeringId, CancellationToken ct = default);
}
