using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Submissions.Windows.Dtos;

namespace LE.UI.Rcl.Features.Submissions.Windows.Services;

/// <summary>The signed-in student's own submission windows. The API takes the student from the account, never from these calls.</summary>
public interface IStudentSubmissionsClient
{
    Task<AppResponse<IReadOnlyList<StudentWindowResponse>>> GetWindowsAsync(CancellationToken ct = default);

    Task<AppResponse<StudentWindowDetailResponse>> GetWindowAsync(Guid windowId, CancellationToken ct = default);

    Task<AppResponse<FileContentResponse>> DownloadBookletAsync(Guid windowId, CancellationToken ct = default);

    Task<AppResponse<StudentReceiptResponse>> UploadScriptAsync(Guid windowId, Stream content, string fileName, CancellationToken ct = default);
}
