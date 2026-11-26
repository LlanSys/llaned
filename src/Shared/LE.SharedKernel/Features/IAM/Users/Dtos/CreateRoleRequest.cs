using System.ComponentModel.DataAnnotations;

namespace LE.SharedKernel.Features.IAM.Users.Dtos;

public sealed record CreateRoleRequest([Required, StringLength(80)] string Name);
