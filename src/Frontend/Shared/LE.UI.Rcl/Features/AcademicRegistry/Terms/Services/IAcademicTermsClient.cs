using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;
using LE.SharedKernel.Features.AcademicRegistry.Terms.Dtos;

namespace LE.UI.Rcl.Features.AcademicRegistry.Terms.Services;

public interface IAcademicTermsClient
{
    Task<AppResponse<AcademicPage<TermResponse>>> GetTermsAsync(AcademicListQuery query, CancellationToken ct = default);

    Task<AppResponse<TermResponse>> SaveTermAsync(Guid? id, TermRequest request, CancellationToken ct = default);

    Task<AppResponse<TermResponse>> ActivateTermAsync(Guid id, CancellationToken ct = default);

    Task<AppResponse<TermResponse>> CloseTermAsync(Guid id, CancellationToken ct = default);
}
