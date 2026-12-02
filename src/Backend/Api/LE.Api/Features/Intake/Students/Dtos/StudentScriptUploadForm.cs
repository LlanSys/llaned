using System.ComponentModel.DataAnnotations;

namespace LE.Api.Features.Intake.Students.Dtos;

public sealed class StudentScriptUploadForm
{
    [Required]
    public IFormFile File { get; set; } = null!;
}
