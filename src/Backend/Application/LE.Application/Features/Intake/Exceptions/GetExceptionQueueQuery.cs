using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Intake.Common;
using LE.Application.Utilities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Intake.Exceptions.Dtos;
using MediatR;

namespace LE.Application.Features.Intake.Exceptions;

/// <summary>The exception queue for one batch, or across every batch the actor can take scripts for.</summary>
public sealed record GetExceptionQueueQuery(IntakeActor Actor, Guid? BatchId, string? Status) : IRequest<AppResponse<IReadOnlyList<ExceptionQueueItemResponse>>>, IUncachedQuery
{
    string IUncachedQuery.CacheBypassReason => "The exception queue is written by background intake jobs and must show new exceptions immediately.";
}
