using LE.Domain.Features.AcademicRegistry.Students.Entities;
using LE.Domain.Features.AcademicRegistry.Students.Enums;
using LE.Domain.Features.AcademicRegistry.Students.ReadModels;

namespace LE.Domain.Features.AcademicRegistry.Students.Contracts.Repositories;

/// <summary>Persistence-specific roster reads and import lookups.</summary>
public interface IRosterRepository
{
    Task<(IReadOnlyList<RosterEntry> Items, int Total)> GetPageAsync(
        Guid offeringId,
        string? search,
        EnrollmentStatus? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken);

    /// <summary>Tracked students whose normalised registration numbers are listed, including archived ones.</summary>
    Task<List<Student>> FindStudentsForImportAsync(IReadOnlyCollection<string> registrationNumbers, CancellationToken cancellationToken);

    /// <summary>Tracked enrollments for the offering and the listed students.</summary>
    Task<List<Enrollment>> FindEnrollmentsAsync(Guid offeringId, IReadOnlyCollection<Guid> studentIds, CancellationToken cancellationToken);

    Task<Enrollment?> FindEnrollmentAsync(Guid offeringId, Guid studentId, CancellationToken cancellationToken);

    Task AddStudentAsync(Student student, CancellationToken cancellationToken);

    Task AddEnrollmentAsync(Enrollment enrollment, CancellationToken cancellationToken);

    Task AddImportAsync(RosterImport rosterImport, CancellationToken cancellationToken);

    Task<IReadOnlyList<RosterImport>> GetImportsAsync(Guid offeringId, int take, CancellationToken cancellationToken);
}
