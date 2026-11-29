using System.ComponentModel.DataAnnotations;

namespace LE.Api.Features.Intake.Scripts.Dtos;

public sealed class ScriptUploadForm
{
    [Required]
    public IFormFile File { get; set; } = null!;

    /// <summary>Optional: matches the script to this student without reading its QR codes.</summary>
    [StringLength(64)]
    public string? RegistrationNumber
    {
        get; set;
    }
}
