using LE.Domain.Features.AcademicRegistry.Students.Contracts.Repositories;
using LE.Domain.Features.AcademicRegistry.Students.Entities;
using LE.Domain.Features.AcademicRegistry.Students.Enums;
using LE.Domain.Features.AcademicRegistry.Students.ReadModels;
using LE.Persistence.Features.AcademicRegistry.DataContext;
using Microsoft.EntityFrameworkCore;

namespace LE.Persistence.Features.AcademicRegistry.Students.Repositories;

public sealed class RosterRepository(AcademicRegistryDBContext dbContext) : IRosterRepository
{
    public async Task<(IReadOnlyList<RosterEntry> Items, int Total)> GetPageAsync(
        Guid offeringId,
        string? search,
        EnrollmentStatus? status,
        int page,
        int pageSize,
        CancellationToken cancellationToken)
    {
        var query =
            from enrollment in dbContext.Enrollments.AsNoTracking()
            join student in dbContext.Students.AsNoTracking() on enrollment.StudentId equals student.Id
            where enrollment.OfferingId == offeringId
            select new
            {
                enrollment,
                student
            };

        if (status is { } wanted)
        {
            query = query.Where(row => row.enrollment.Status == wanted);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = "%" + search.Trim().Replace("%", string.Empty, StringComparison.Ordinal) + "%";
            query = query.Where(row => EF.Functions.ILike(row.student.RegistrationNumber, term)
                || EF.Functions.ILike(row.student.FullName, term));
        }

        var total = await query.CountAsync(cancellationToken).ConfigureAwait(false);
        var items = await query
            .OrderBy(row => row.student.RegistrationNumber)
            .ThenBy(row => row.enrollment.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(row => new RosterEntry(
                row.enrollment.Id,
                row.student.Id,
                row.student.RegistrationNumber,
                row.student.FullName,
                row.student.Email,
                row.student.ProgrammeId,
                row.enrollment.Status,
                row.enrollment.CreatedAt))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        return (items, total);
    }

    public async Task<List<Student>> SearchStudentsAsync(string search, int take, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(search);
        var text = search.Trim().Replace("\\", "\\\\", StringComparison.Ordinal).Replace("%", "\\%", StringComparison.Ordinal).Replace("_", "\\_", StringComparison.Ordinal);
        var term = $"%{text}%";
        return await dbContext.Students.AsNoTracking()
            .Where(student => EF.Functions.ILike(student.RegistrationNumber, term, "\\") || EF.Functions.ILike(student.FullName, term, "\\"))
            .OrderBy(student => student.RegistrationNumber)
            .ThenBy(student => student.Id)
            .Take(take)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<List<Student>> FindStudentsForImportAsync(
        IReadOnlyCollection<string> registrationNumbers,
        CancellationToken cancellationToken)
    {
        return await dbContext.Students
            .Where(student => registrationNumbers.Contains(student.RegistrationNumber))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<List<Enrollment>> FindEnrollmentsAsync(
        Guid offeringId,
        IReadOnlyCollection<Guid> studentIds,
        CancellationToken cancellationToken)
    {
        return await dbContext.Enrollments
            .Where(enrollment => enrollment.OfferingId == offeringId && studentIds.Contains(enrollment.StudentId))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task<Enrollment?> FindEnrollmentAsync(Guid offeringId, Guid studentId, CancellationToken cancellationToken)
    {
        return await dbContext.Enrollments
            .FirstOrDefaultAsync(enrollment => enrollment.OfferingId == offeringId && enrollment.StudentId == studentId,
                cancellationToken)
            .ConfigureAwait(false);
    }

    public async Task AddStudentAsync(Student student, CancellationToken cancellationToken)
    {
        await dbContext.Students.AddAsync(student, cancellationToken).ConfigureAwait(false);
    }

    public async Task AddEnrollmentAsync(Enrollment enrollment, CancellationToken cancellationToken)
    {
        await dbContext.Enrollments.AddAsync(enrollment, cancellationToken).ConfigureAwait(false);
    }

    public async Task AddImportAsync(RosterImport rosterImport, CancellationToken cancellationToken)
    {
        await dbContext.RosterImports.AddAsync(rosterImport, cancellationToken).ConfigureAwait(false);
    }

    public async Task<IReadOnlyList<RosterImport>> GetImportsAsync(Guid offeringId, int take, CancellationToken cancellationToken)
    {
        return await dbContext.RosterImports
            .AsNoTracking()
            .Where(item => item.OfferingId == offeringId)
            .OrderByDescending(item => item.CreatedAt)
            .ThenByDescending(item => item.Id)
            .Take(take)
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);
    }
}
