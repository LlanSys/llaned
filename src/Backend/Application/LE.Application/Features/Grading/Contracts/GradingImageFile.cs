namespace LE.Application.Features.Grading.Contracts;

public sealed record GradingImageFile(byte[] Content, string ContentType, string FileName);
