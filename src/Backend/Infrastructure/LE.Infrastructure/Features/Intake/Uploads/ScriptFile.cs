namespace LE.Infrastructure.Features.Intake.Uploads;

/// <summary>An upload that passed the file checks: its safe name, private storage key, checksum, size and page count.</summary>
internal sealed record ScriptFile(string FileName, string StorageKey, string Sha256, long SizeBytes, int PageCount);
