namespace LE.SharedKernel.Features.Reporting.Reports.Dtos;

public sealed record ReportStudentResponse(Guid Id, string RegistrationNumber, string FullName, string? ProgrammeName);
