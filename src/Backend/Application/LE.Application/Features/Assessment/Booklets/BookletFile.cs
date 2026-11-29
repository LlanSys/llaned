namespace LE.Application.Features.Assessment.Booklets;

public sealed record BookletFile(byte[] Content, string FileName, int StudentCount);
