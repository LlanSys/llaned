namespace LE.Application.Features.Reporting.Marksheets;

public sealed record MarksheetFile(byte[] Content, string ContentType, string FileName);
