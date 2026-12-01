namespace LE.Application.Features.Grading.Contracts;

/// <summary>A page image sent to the model: its page number and PNG bytes, already downscaled to the configured edge.</summary>
public sealed record GradingPageImage(int PageNumber, ReadOnlyMemory<byte> Png, int Width, int Height);
