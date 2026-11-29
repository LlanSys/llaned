namespace LE.SharedKernel.Features.Assessment.Schemes.Dtos;

public sealed class ReviseSchemeRequest
{
    public string Reason { get; set; } = string.Empty;
    public SchemeRequest Scheme { get; set; } = new();
}
