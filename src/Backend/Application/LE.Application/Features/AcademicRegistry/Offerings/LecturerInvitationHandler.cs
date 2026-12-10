using LE.Application.Features.AcademicRegistry.Common;
using LE.Application.Features.IAM.Users.Commands;
using LE.Application.Features.IAM.Users.Queries;
using LE.Domain.Features.AcademicRegistry.Contracts;
using LE.Domain.Features.AcademicRegistry.Offerings.Enums;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;
using LE.SharedKernel.Features.IAM.Users;
using LE.SharedKernel.Features.Shared.Common.Enums;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LE.Application.Features.AcademicRegistry.Offerings;

/// <summary>
/// Lecturer invitations across contexts: this context checks the offering and its class lists, IAM creates the account
/// and sends the invitation (named commands), and the assignment goes through <see cref="AssignLecturerCommand"/>.
/// Lecturers stay referenced by their account identifier only.
/// </summary>
internal sealed partial class LecturerInvitationHandler(
    IAcademicRegistryUnitOfWork unit,
    ISender sender,
    ILogger<LecturerInvitationHandler> logger)
    : IRequestHandler<InviteLecturerCommand, AppResponse<OfferingDetailResponse>>,
        IRequestHandler<ResendLecturerInvitationCommand, AppResponse<OfferingDetailResponse>>
{
    public Task<AppResponse<OfferingDetailResponse>> Handle(InviteLecturerCommand request, CancellationToken cancellationToken)
    {
        return AcademicOutcome.RunAsync(async () =>
        {
            var body = request.Request;
            AcademicOutcome.ParseEnum<LecturerRole>(body.Role, "Choose a supported lecturer role.");

            if (await CheckOfferingAsync(request.OfferingId, cancellationToken).ConfigureAwait(false) is { } unavailable)
            {
                return unavailable;
            }

            // Class lists hold students who may not have an account yet; IAM refuses student accounts itself.
            var email = body.Email.Trim();
            var listEmail = email.ToLowerInvariant();

            if (await unit.Students.AnyAsync(student => student.Email == listEmail, cancellationToken).ConfigureAwait(false))
            {
                return AppResponses.Failure<OfferingDetailResponse>(new AppError(ErrorType.BusinessRule, LecturerInvitationErrors.Student,
                    "This email belongs to a student, so it can't be invited as a lecturer."));
            }

            var account = await sender.Send(new CreateInvitedLecturerAccountCommand(body.FirstName.Trim(), body.LastName.Trim(), email),
                cancellationToken).ConfigureAwait(false);

            if (!account.IsSuccess || string.IsNullOrEmpty(account.Data))
            {
                return account.Error is { } error
                    ? AppResponses.Failure<OfferingDetailResponse>(error) with
                    {
                        Message = account.Message
                    }
                    : AppResponses.Failure<OfferingDetailResponse>(account.Message ?? "The lecturer could not be invited.");
            }

            var assigned = await sender.Send(new AssignLecturerCommand(request.OfferingId,
                new AssignLecturerRequest { UserId = account.Data, Role = body.Role }), cancellationToken).ConfigureAwait(false);

            if (!assigned.IsSuccess)
            {
                // The account stays; the registrar can find the person and assign them again.
                LogAssignmentFailed(logger, request.OfferingId, account.Data);
                return assigned;
            }

            var sent = await sender.Send(new InviteAdminUserCommand(account.Data), cancellationToken).ConfigureAwait(false);

            if (!sent.IsSuccess)
            {
                LogInvitationNotSent(logger, account.Data);
            }

            return assigned with
            {
                Message = sent.IsSuccess
                    ? "Lecturer invited and added to the course."
                    : "Lecturer added to the course, but the invitation email couldn't be sent. Use Resend."
            };
        });
    }

    public Task<AppResponse<OfferingDetailResponse>> Handle(ResendLecturerInvitationCommand request, CancellationToken cancellationToken)
    {
        return AcademicOutcome.RunAsync(async () =>
        {
            var userId = request.UserId.Trim();
            var assigned = await unit.Offerings.AnyAsync(offering => offering.Id == request.OfferingId
                && offering.Lecturers.Any(lecturer => lecturer.UserId == userId), cancellationToken).ConfigureAwait(false);

            if (!assigned)
            {
                return AppResponses.NotFound<OfferingDetailResponse>("This lecturer is not assigned to the offering.");
            }

            var directory = await sender.Send(new ResolveStaffDirectoryQuery([userId]), cancellationToken).ConfigureAwait(false);
            var entry = directory.Data?.FirstOrDefault();

            if (entry is null)
            {
                return AppResponses.Failure<OfferingDetailResponse>("This lecturer's account isn't active. Ask your administrator.");
            }

            if (!entry.Invited)
            {
                return AppResponses.Failure<OfferingDetailResponse>("This lecturer has already set up their account.");
            }

            var sent = await sender.Send(new InviteAdminUserCommand(userId), cancellationToken).ConfigureAwait(false);

            if (!sent.IsSuccess)
            {
                LogInvitationNotSent(logger, userId);
                return AppResponses.Failure<OfferingDetailResponse>("The invitation couldn't be sent. Please try again.");
            }

            var detail = await sender.Send(new GetOfferingQuery(request.OfferingId), cancellationToken).ConfigureAwait(false);
            return detail with
            {
                Message = "Invitation sent again."
            };
        });
    }

    private async Task<AppResponse<OfferingDetailResponse>?> CheckOfferingAsync(Guid offeringId, CancellationToken cancellationToken)
    {
        var offering = await unit.Offerings.FirstOrDefaultAsync(query => query.Where(item => item.Id == offeringId)
            .Select(item => new { item.TermId, item.Status }), cancellationToken).ConfigureAwait(false);

        if (offering is null)
        {
            return AppResponses.NotFound<OfferingDetailResponse>("Offering not found.");
        }

        if (offering.Status == OfferingStatus.Closed)
        {
            return AppResponses.Failure<OfferingDetailResponse>("This offering is closed and can no longer be changed.");
        }

        // Check the term before creating an account, so a closed term leaves no account behind.
        var term = await unit.Terms.FirstOrDefaultAsync(item => item.Id == offering.TermId, cancellationToken).ConfigureAwait(false);
        term?.EnsureOpen();
        return null;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Invited lecturer account {UserId} was created but could not be added to offering {OfferingId}.")]
    private static partial void LogAssignmentFailed(ILogger logger, Guid offeringId, string userId);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The invitation email for lecturer account {UserId} could not be sent.")]
    private static partial void LogInvitationNotSent(ILogger logger, string userId);
}
