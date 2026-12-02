using System.ComponentModel.DataAnnotations;

namespace LE.UI.Blazor.Features.Submissions.SignIn.Models;

internal sealed class StudentCodeRequestModel
{
    [Required(ErrorMessage = "Enter your registration number.")]
    [StringLength(64, ErrorMessage = "Enter your registration number.")]
    public string RegistrationNumber { get; set; } = string.Empty;
}
