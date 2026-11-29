namespace LE.Application.Contracts.Interfaces.Common;

public sealed record FileScanResult(
    FileScanVerdict Verdict, string Engine, string Definitions, DateTimeOffset? DefinitionsAt,
    string ReasonCode);
