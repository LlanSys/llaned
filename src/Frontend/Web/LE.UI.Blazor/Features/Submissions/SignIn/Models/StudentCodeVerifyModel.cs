using System.ComponentModel.DataAnnotations;

namespace LE.UI.Blazor.Features.Submissions.SignIn.Models;

internal sealed class StudentCodeVerifyModel
{
    [Required(ErrorMessage = "Enter the 6-digit code from your email.")]
    [RegularExpression("^[0-9]{6}$", ErrorMessage = "Enter the 6-digit code from your email.")]
    public string Code { get; set; } = string.Empty;
}
