namespace LE.SharedKernel.Features.Intake.Scripts.Dtos;

/// <summary>A page: whether its QR verified, the student and page it names, and whether a review image exists.</summary>
public sealed record ScriptPageResponse(
    int PageNumber,
    bool QrVerified,
    Guid? QrStudentId,
    int? QrPage,
    bool HasImage);
