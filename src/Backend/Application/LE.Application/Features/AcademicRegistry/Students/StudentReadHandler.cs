using LE.Domain.Features.AcademicRegistry.Common;
using LE.Domain.Features.AcademicRegistry.Contracts;
using LE.Domain.Features.AcademicRegistry.Students.Entities;
using LE.Domain.Features.AcademicRegistry.Students.Enums;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.AcademicRegistry.Students;

/// <summary>Serves the named student reads used by student sign-in and student submissions. Always live.</summary>
internal sealed class StudentReadHandler(IAcademicRegistryUnitOfWork unit)
    : IRequestHandler<GetStudentForSignInQuery, AppResponse<StudentSignInRecord>>,
        IRequestHandler<GetStudentEnrollmentsQuery, AppResponse<StudentEnrollments>>
{
    private const string NotFound = "Student not found.";

    public async Task<AppResponse<StudentSignInRecord>> Handle(GetStudentForSignInQuery request, CancellationToken cancellationToken)
    {
        string registrationNumber;

        try
        {
            registrationNumber = Student.NormalizeRegistrationNumber(request.RegistrationNumber);
        }
        catch (AcademicRuleException)
        {
            // An invalid registration number cannot match anyone; the caller treats it like an unknown one.
            return AppResponses.NotFound<StudentSignInRecord>(NotFound);
        }

        var student = (await unit.Students.ListAsync(query => query.Where(item => item.RegistrationNumber == registrationNumber).Take(1)
            .Select(item => new { item.Id, item.RegistrationNumber, item.FullName, item.Email }), cancellationToken).ConfigureAwait(false))
            .FirstOrDefault();

        if (student is null)
        {
            return AppResponses.NotFound<StudentSignInRecord>(NotFound);
        }

        var offerings = await ActiveOfferingsAsync(student.Id, cancellationToken).ConfigureAwait(false);
        return AppResponses.Success(new StudentSignInRecord(student.Id, student.RegistrationNumber, student.FullName, student.Email, offerings.Count > 0));
    }

    public async Task<AppResponse<StudentEnrollments>> Handle(GetStudentEnrollmentsQuery request, CancellationToken cancellationToken)
    {
        var student = (await unit.Students.ListAsync(query => query.Where(item => item.Id == request.StudentId).Take(1)
            .Select(item => new { item.Id, item.RegistrationNumber, item.FullName, item.Email }), cancellationToken).ConfigureAwait(false))
            .FirstOrDefault();

        if (student is null)
        {
            return AppResponses.NotFound<StudentEnrollments>(NotFound);
        }

        var offerings = await ActiveOfferingsAsync(student.Id, cancellationToken).ConfigureAwait(false);
        return AppResponses.Success(new StudentEnrollments(student.Id, student.RegistrationNumber, student.FullName, student.Email, offerings));
    }

    /// <summary>Offerings (still on record) the student is actively enrolled on.</summary>
    private async Task<IReadOnlyList<Guid>> ActiveOfferingsAsync(Guid studentId, CancellationToken cancellationToken)
    {
        var enrolled = await unit.Enrollments.ListAsync(query => query
            .Where(item => item.StudentId == studentId && item.Status == EnrollmentStatus.Active)
            .Select(item => item.OfferingId), cancellationToken).ConfigureAwait(false);

        if (enrolled.Count == 0)
        {
            return [];
        }

        return await unit.Offerings.ListAsync(query => query.Where(item => enrolled.Contains(item.Id)).Select(item => item.Id), cancellationToken)
            .ConfigureAwait(false);
    }
}
