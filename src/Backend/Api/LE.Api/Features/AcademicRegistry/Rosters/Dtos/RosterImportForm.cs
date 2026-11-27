using System.ComponentModel.DataAnnotations;

namespace LE.Api.Features.AcademicRegistry.Rosters.Dtos;

public sealed class RosterImportForm
{
    [Required]
    public IFormFile File { get; set; } = default!;
}
