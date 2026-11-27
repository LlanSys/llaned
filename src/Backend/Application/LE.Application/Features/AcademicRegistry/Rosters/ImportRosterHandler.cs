using System.Text.Json;
using LE.Application.Features.AcademicRegistry.Common;
using LE.Application.Features.AcademicRegistry.Rosters.Contracts;
using LE.Domain.Features.AcademicRegistry.Common;
using LE.Domain.Features.AcademicRegistry.Contracts;
using LE.Domain.Features.AcademicRegistry.Students.Entities;
using LE.Domain.Features.AcademicRegistry.Students.Enums;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Rosters.Dtos;
using MediatR;

namespace LE.Application.Features.AcademicRegistry.Rosters;

/// <summary>
/// Imports a roster file in one transaction. Every row is validated first; if any row is rejected nothing is
/// written and the report lists the reasons. Otherwise students are upserted by normalised registration
/// number, enrolled on the offering, and the import is recorded.
/// </summary>
internal sealed class ImportRosterHandler(IAcademicRegistryUnitOfWork unit, IRosterFileParser parser, TimeProvider clock)
    : IRequestHandler<ImportRosterCommand, AppResponse<RosterImportReport>>
{
    private static readonly JsonSerializerOptions ReportJson = new(JsonSerializerDefaults.Web);

    public async Task<AppResponse<RosterImportReport>> Handle(ImportRosterCommand request, CancellationToken cancellationToken)
    {
        var problem = await RosterHandler.RosterProblemAsync(unit, request.OfferingId, cancellationToken).ConfigureAwait(false);

        if (problem is not null)
        {
            return AppResponses.Failure<RosterImportReport>(problem);
        }

        var parsed = await parser.ParseAsync(request.Content, cancellationToken).ConfigureAwait(false);

        if (parsed.Error is not null)
        {
            return AppResponses.Failure<RosterImportReport>(parsed.Error);
        }

        var fileName = RosterImport.NormalizeFileName(request.FileName);
        var programmes = await ResolveProgrammesAsync(parsed.Rows, cancellationToken).ConfigureAwait(false);
        var (valid, rejected) = Validate(parsed.Rows, programmes);
        var report = await unit.ExecuteInTransactionAsync(
            () => ApplyAsync(request, fileName, valid, rejected, cancellationToken), cancellationToken).ConfigureAwait(false);

        await unit.PublishCommittedEventsAsync(cancellationToken).ConfigureAwait(false);
        var message = report.Applied ? "Roster imported." : "No changes were made. Fix the rejected rows and import again.";
        return AppResponses.Success(message, report);
    }

    private async Task<RosterImportReport> ApplyAsync(
        ImportRosterCommand request,
        string fileName,
        List<ValidRow> rows,
        List<RosterRejectedRow> rejected,
        CancellationToken cancellationToken)
    {
        await unit.Offerings.LockAsync(request.OfferingId, cancellationToken).ConfigureAwait(false);
        var numbers = rows.Select(row => row.RegistrationNumber).ToList();
        var students = (await unit.Rosters.FindStudentsForImportAsync(numbers, cancellationToken).ConfigureAwait(false))
            .ToDictionary(student => student.RegistrationNumber, StringComparer.Ordinal);

        var enrollments = (await unit.Rosters.FindEnrollmentsAsync(request.OfferingId,
                students.Values.Select(student => student.Id).ToList(), cancellationToken).ConfigureAwait(false))
            .ToDictionary(enrollment => enrollment.StudentId);

        var created = 0;
        var updated = 0;
        var enrolled = 0;
        var alreadyEnrolled = 0;
        var apply = rejected.Count == 0;

        foreach (var row in rows)
        {
            if (!students.TryGetValue(row.RegistrationNumber, out var student))
            {
                created++;
                enrolled++;

                if (apply)
                {
                    student = Student.Create(row.RegistrationNumber, row.FullName, row.Email, row.ProgrammeId);
                    await unit.Rosters.AddStudentAsync(student, cancellationToken).ConfigureAwait(false);
                    await unit.Rosters.AddEnrollmentAsync(Enrollment.Create(request.OfferingId, student.Id), cancellationToken)
                        .ConfigureAwait(false);
                }

                continue;
            }

            if (WouldChange(student, row))
            {
                updated++;

                if (apply)
                {
                    student.UpdateDetails(row.FullName, row.Email, row.ProgrammeId ?? student.ProgrammeId);
                }
            }

            if (!enrollments.TryGetValue(student.Id, out var enrollment))
            {
                enrolled++;

                if (apply)
                {
                    await unit.Rosters.AddEnrollmentAsync(Enrollment.Create(request.OfferingId, student.Id), cancellationToken)
                        .ConfigureAwait(false);
                }
            }
            else if (enrollment.Status == EnrollmentStatus.Withdrawn)
            {
                enrolled++;

                if (apply)
                {
                    enrollment.Reinstate();
                }
            }
            else
            {
                alreadyEnrolled++;
            }
        }

        var totalRows = rows.Count + rejected.Count;

        if (!apply)
        {
            // Nothing was written, so the change counts are zero; the report lists the rejected rows only.
            return new RosterImportReport(null, fileName, false, totalRows, 0, 0, 0, 0, rejected.Count, rejected);
        }

        var counts = new RosterImportCounts(totalRows, created, updated, enrolled, alreadyEnrolled, 0);
        var record = RosterImport.Record(request.OfferingId, fileName, request.ActorId, counts,
            JsonSerializer.Serialize(counts, ReportJson), clock.GetUtcNow());

        await unit.Rosters.AddImportAsync(record, cancellationToken).ConfigureAwait(false);
        await unit.CompleteAsync(cancellationToken).ConfigureAwait(false);
        return new RosterImportReport(record.Id, record.FileName, true, totalRows, created, updated, enrolled, alreadyEnrolled, 0, []);
    }

    private async Task<Dictionary<string, Guid>> ResolveProgrammesAsync(IReadOnlyList<RosterFileRow> rows, CancellationToken cancellationToken)
    {
        var codes = rows.Select(row => AcademicCode.Normalize(row.ProgrammeCode)).Where(code => code.Length > 0).Distinct().ToList();

        if (codes.Count == 0)
        {
            return [];
        }

        var found = await unit.Programmes.ListAsync(query => query.Where(item => codes.Contains(item.Code))
            .Select(item => new { item.Code, item.Id }), cancellationToken).ConfigureAwait(false);

        return found.ToDictionary(item => item.Code, item => item.Id, StringComparer.Ordinal);
    }

    private static (List<ValidRow> Valid, List<RosterRejectedRow> Rejected) Validate(
        IReadOnlyList<RosterFileRow> rows,
        Dictionary<string, Guid> programmes)
    {
        var valid = new List<ValidRow>(rows.Count);
        var rejected = new List<RosterRejectedRow>();

        foreach (var row in rows)
        {
            if (row.Error is not null)
            {
                rejected.Add(new RosterRejectedRow(row.LineNumber, NullIfEmpty(row.RegistrationNumber), row.Error));
                continue;
            }

            try
            {
                var probe = Student.Create(row.RegistrationNumber, row.FullName, row.Email, null);
                Guid? programmeId = null;
                var programmeCode = AcademicCode.Normalize(row.ProgrammeCode);

                if (programmeCode.Length > 0)
                {
                    if (!programmes.TryGetValue(programmeCode, out var id))
                    {
                        rejected.Add(new RosterRejectedRow(row.LineNumber, probe.RegistrationNumber,
                            $"Programme code '{programmeCode}' was not found."));

                        continue;
                    }

                    programmeId = id;
                }

                valid.Add(new ValidRow(probe.RegistrationNumber, probe.FullName, probe.Email, programmeId));
            }
            catch (AcademicRuleException exception)
            {
                rejected.Add(new RosterRejectedRow(row.LineNumber, NullIfEmpty(row.RegistrationNumber), exception.Message));
            }
        }

        return (valid, rejected);
    }

    private static bool WouldChange(Student student, ValidRow row)
    {
        return !string.Equals(student.FullName, row.FullName, StringComparison.Ordinal)
            || !string.Equals(student.Email, row.Email, StringComparison.Ordinal)
            || (row.ProgrammeId is not null && student.ProgrammeId != row.ProgrammeId);
    }

    private static string? NullIfEmpty(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private sealed record ValidRow(string RegistrationNumber, string FullName, string? Email, Guid? ProgrammeId);
}
