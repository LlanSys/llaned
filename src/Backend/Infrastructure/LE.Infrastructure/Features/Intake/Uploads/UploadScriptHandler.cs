using LE.Application.Features.AcademicRegistry.Offerings;
using LE.Application.Features.Intake.Common;
using LE.Application.Features.Intake.Scripts;
using LE.Domain.Features.Intake.Contracts;
using LE.Domain.Features.Intake.Scripts.Entities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Intake.Scripts.Dtos;
using MediatR;

namespace LE.Infrastructure.Features.Intake.Uploads;

/// <summary>
/// Staff script upload: the offering's lead or assistant lecturer (or intake.manage-all) uploads to an open batch.
/// The file goes through the shared <see cref="ScriptUploadCore"/>.
/// </summary>
internal sealed class UploadScriptHandler(
    IIntakeUnitOfWork unit,
    ISender sender,
    ScriptUploadCore core,
    TimeProvider clock) : IRequestHandler<UploadScriptCommand, AppResponse<ScriptSummaryResponse>>
{
    public async Task<AppResponse<ScriptSummaryResponse>> Handle(UploadScriptCommand request, CancellationToken cancellationToken)
    {
        var batch = await unit.Batches.LoadAsync(request.BatchId, cancellationToken).ConfigureAwait(false);
        var offerings = batch is null ? null : (await sender.Send(new GetOfferingAccessQuery([batch.CourseOfferingId], request.Actor.UserId),
            cancellationToken).ConfigureAwait(false)).Data;

        var access = offerings is { Count: > 0 } ? offerings[0] : null;

        if (batch is null || !IntakeAccessRules.Allows(request.Actor, access))
        {
            return AppResponses.NotFound<ScriptSummaryResponse>("Batch not found.");
        }

        if (!batch.AcceptsUploads)
        {
            return AppResponses.Failure<ScriptSummaryResponse>("Uploads are closed for this batch.");
        }

        var saved = await core.SaveAsync(batch, new ScriptUploadInput(request.FileName, request.Length, request.Content),
            file => Script.Create(batch.Id, file.FileName, file.StorageKey, file.Sha256, file.SizeBytes, file.PageCount, request.RegistrationNumber,
                request.Actor.UserId, clock.GetUtcNow()), null, cancellationToken).ConfigureAwait(false);

        if (!saved.IsSuccess || saved.Data is not { } script)
        {
            return ScriptUploadFailure.As<ScriptSummaryResponse>(saved);
        }

        return AppResponses.Success("Script uploaded.", new ScriptSummaryResponse(script.Id, script.BatchId, script.FileName, script.Status.ToString(), null,
            null, null, null, null, script.PageCount, 0, script.UploadedAt));
    }
}
