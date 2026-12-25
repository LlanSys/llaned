using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;
using LE.SharedKernel.Features.Submissions.Marks.Dtos;
using LE.SharedKernel.Features.Submissions.Windows.Dtos;

namespace LE.UI.Rcl.Features.Submissions.Windows.Services;

/// <summary>The signed-in student's own submission windows and released marks. The API takes the student from the account, never from these calls.</summary>
public interface IStudentSubmissionsClient
{
    Task<AppResponse<AcademicPage<StudentWindowResponse>>> GetWindowsAsync(int page, int pageSize, CancellationToken ct = default);

    Task<AppResponse<StudentWindowDetailResponse>> GetWindowAsync(Guid windowId, CancellationToken ct = default);

    Task<AppResponse<FileContentResponse>> DownloadBookletAsync(Guid windowId, CancellationToken ct = default);

    Task<AppResponse<StudentReceiptResponse>> UploadScriptAsync(Guid windowId, Stream content, string fileName, CancellationToken ct = default);

    Task<AppResponse<IReadOnlyList<StudentMarkResponse>>> GetMarksAsync(CancellationToken ct = default);

    Task<AppResponse<StudentMarkDetailResponse>> GetMarkAsync(Guid id, CancellationToken ct = default);
}
