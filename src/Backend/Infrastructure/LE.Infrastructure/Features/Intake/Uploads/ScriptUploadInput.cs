namespace LE.Infrastructure.Features.Intake.Uploads;

/// <summary>
/// One uploaded file as received. DuplicateOfStudent narrows the duplicate-file check to that student's own uploads
/// (a student upload); without it the whole batch is checked (a staff upload).
/// </summary>
internal sealed record ScriptUploadInput(string FileName, long Length, Stream Content, Guid? DuplicateOfStudent = null);
