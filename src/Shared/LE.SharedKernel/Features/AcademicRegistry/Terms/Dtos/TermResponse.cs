namespace LE.SharedKernel.Features.AcademicRegistry.Terms.Dtos;

public sealed record TermResponse(Guid Id, string Name, string Kind, DateOnly StartsOn, DateOnly EndsOn, string Status);
