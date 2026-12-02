namespace LE.SharedKernel.Features.Submissions.Windows.Dtos;

/// <summary>A window with the receipt for the upload that counts (if any) and every upload the student made, newest first.</summary>
public sealed record StudentWindowDetailResponse(
    StudentWindowResponse Window,
    StudentReceiptResponse? Receipt,
    IReadOnlyList<StudentReceiptResponse> Uploads);
