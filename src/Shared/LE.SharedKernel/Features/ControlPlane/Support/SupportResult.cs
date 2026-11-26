using LE.SharedKernel.Features.IAM.Users.Dtos;
namespace LE.SharedKernel.Features.ControlPlane.Support;
public sealed record SupportResult(SupportGrantResponse Grant, LoginResponse? Session = null);
