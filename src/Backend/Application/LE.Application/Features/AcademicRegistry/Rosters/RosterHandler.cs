using LE.Application.Features.AcademicRegistry.Common;
using LE.Domain.Features.AcademicRegistry.Common;
using LE.Domain.Features.AcademicRegistry.Contracts;
using LE.Domain.Features.AcademicRegistry.Offerings.Enums;
using LE.Domain.Features.AcademicRegistry.Students.Entities;
using LE.Domain.Features.AcademicRegistry.Students.Enums;
using LE.Domain.Features.AcademicRegistry.Terms.Enums;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Common.Dtos;
using LE.SharedKernel.Features.AcademicRegistry.Rosters.Dtos;
using MediatR;

namespace LE.Application.Features.AcademicRegistry.Rosters;

internal sealed class RosterHandler(IAcademicRegistryUnitOfWork unit)
    : IRequestHandler<EnrollStudentCommand, AppResponse<RosterEntryResponse>>,
        IRequestHandler<WithdrawStudentCommand, AppResponse<bool>>,
        IRequestHandler<GetRosterQuery, AppResponse<AcademicPage<RosterEntryResponse>>>,
        IRequestHandler<GetRosterImportsQuery, AppResponse<IReadOnlyList<RosterImportSummaryResponse>>>
{
    public Task<AppResponse<RosterEntryResponse>> Handle(EnrollStudentCommand request, CancellationToken cancellationToken)
    {
        return AcademicOutcome.RunAsync(async () =>
        {
            var problem = await RosterOpenAsync(request.OfferingId, cancellationToken).ConfigureAwait(false);

            if (problem is not null)
            {
                return AppResponses.Failure<RosterEntryResponse>(problem);
            }

            var body = request.Request;
            var registrationNumber = Student.NormalizeRegistrationNumber(body.RegistrationNumber);
            Guid? programmeId = null;

            if (!string.IsNullOrWhiteSpace(body.ProgrammeCode))
            {
                var programmeCode = AcademicCode.Normalize(body.ProgrammeCode);
                programmeId = await unit.Programmes.FirstOrDefaultAsync(query => query.Where(item => item.Code == programmeCode)
                    .Select(item => (Guid?)item.Id), cancellationToken).ConfigureAwait(false);

                if (programmeId is null)
                {
                    return AppResponses.Failure<RosterEntryResponse>("Programme code not found.");
                }
            }

            var student = (await unit.Rosters.FindStudentsForImportAsync([registrationNumber], cancellationToken).ConfigureAwait(false))
                .FirstOrDefault();

            if (student is null)
            {
                student = Student.Create(registrationNumber, body.FullName, body.Email, programmeId);
                await unit.Rosters.AddStudentAsync(student, cancellationToken).ConfigureAwait(false);
            }
            else
            {
                student.UpdateDetails(body.FullName, body.Email, programmeId ?? student.ProgrammeId);
            }

            var enrollment = await unit.Rosters.FindEnrollmentAsync(request.OfferingId, student.Id, cancellationToken).ConfigureAwait(false);

            if (enrollment is null)
            {
                enrollment = Enrollment.Create(request.OfferingId, student.Id);
                await unit.Rosters.AddEnrollmentAsync(enrollment, cancellationToken).ConfigureAwait(false);
            }
            else if (!enrollment.Reinstate())
            {
                return AcademicOutcome.Conflict<RosterEntryResponse>("This student is already on the roster.");
            }

            await unit.CompleteAsync(cancellationToken).ConfigureAwait(false);
            return AppResponses.Success("Student enrolled.", new RosterEntryResponse(enrollment.Id, student.Id,
                student.RegistrationNumber, student.FullName, student.Email, enrollment.Status.ToString(), enrollment.CreatedAt));
        });
    }

    public Task<AppResponse<bool>> Handle(WithdrawStudentCommand request, CancellationToken cancellationToken)
    {
        return AcademicOutcome.RunAsync(async () =>
        {
            var problem = await RosterOpenAsync(request.OfferingId, cancellationToken).ConfigureAwait(false);

            if (problem is not null)
            {
                return AppResponses.Failure<bool>(problem);
            }

            var enrollment = await unit.Rosters.FindEnrollmentAsync(request.OfferingId, request.StudentId, cancellationToken)
                .ConfigureAwait(false);

            if (enrollment is null)
            {
                return AppResponses.NotFound<bool>("This student is not on the roster.");
            }

            enrollment.Withdraw();
            await unit.CompleteAsync(cancellationToken).ConfigureAwait(false);
            return AppResponses.Success("Student withdrawn.", true);
        });
    }

    public async Task<AppResponse<AcademicPage<RosterEntryResponse>>> Handle(GetRosterQuery request, CancellationToken cancellationToken)
    {
        if (!await unit.Offerings.AnyAsync(item => item.Id == request.OfferingId, cancellationToken).ConfigureAwait(false))
        {
            return AppResponses.NotFound<AcademicPage<RosterEntryResponse>>("Offering not found.");
        }

        var (page, pageSize) = AcademicOutcome.Paging(request.Page, request.PageSize);
        EnrollmentStatus? status = Enum.TryParse<EnrollmentStatus>(request.Status, true, out var parsed) ? parsed : null;
        var (items, total) = await unit.Rosters.GetPageAsync(request.OfferingId, request.Search, status, page, pageSize, cancellationToken)
            .ConfigureAwait(false);

        return AppResponses.Success(new AcademicPage<RosterEntryResponse>(items.Select(item => item.ToResponse()).ToList(),
            total, page, pageSize));
    }

    public async Task<AppResponse<IReadOnlyList<RosterImportSummaryResponse>>> Handle(GetRosterImportsQuery request, CancellationToken cancellationToken)
    {
        var imports = await unit.Rosters.GetImportsAsync(request.OfferingId, 20, cancellationToken).ConfigureAwait(false);
        IReadOnlyList<RosterImportSummaryResponse> items = imports.Select(item => new RosterImportSummaryResponse(item.Id, item.FileName,
            item.TotalRows, item.Created, item.Updated, item.Enrolled, item.AlreadyEnrolled, item.ImportedBy, item.CreatedAt)).ToList();

        return AppResponses.Success(items);
    }

    /// <summary>Returns a reason when the offering's roster cannot change, or null when it can.</summary>
    internal static async Task<string?> RosterProblemAsync(IAcademicRegistryUnitOfWork unit, Guid offeringId, CancellationToken cancellationToken)
    {
        var offering = await unit.Offerings.FirstOrDefaultAsync(query => query.Where(item => item.Id == offeringId)
            .Select(item => new { item.TermId, item.Status }), cancellationToken).ConfigureAwait(false);

        if (offering is null)
        {
            return "Offering not found.";
        }

        if (offering.Status == OfferingStatus.Closed)
        {
            return "This offering is closed and its roster can no longer change.";
        }

        var termClosed = await unit.Terms.AnyAsync(item => item.Id == offering.TermId && item.Status == TermStatus.Closed, cancellationToken)
            .ConfigureAwait(false);

        return termClosed ? "This term is closed and its rosters can no longer change." : null;
    }

    private Task<string?> RosterOpenAsync(Guid offeringId, CancellationToken cancellationToken)
    {
        return RosterProblemAsync(unit, offeringId, cancellationToken);
    }
}
