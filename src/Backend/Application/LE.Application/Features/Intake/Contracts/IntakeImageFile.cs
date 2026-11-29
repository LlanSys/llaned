namespace LE.Application.Features.Intake.Contracts;

public sealed record IntakeImageFile(byte[] Content, string ContentType, string FileName);
