namespace LE.SharedKernel.Features.Review.SecondMarkings.Dtos;

public sealed class SettledMarkRequest
{
    public Guid AnswerId
    {
        get; set;
    }
    public decimal Mark
    {
        get; set;
    }
}
