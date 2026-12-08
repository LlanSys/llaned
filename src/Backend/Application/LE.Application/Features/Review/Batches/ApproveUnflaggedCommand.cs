using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Review.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Review.Batches.Dtos;
using MediatR;

namespace LE.Application.Features.Review.Batches;

/// <summary>Approves every script that needs no attention. Which scripts those are is decided here, never by the caller.</summary>
public sealed record ApproveUnflaggedCommand(ReviewActor Actor, Guid BatchReviewId) : IRequest<AppResponse<BulkApproveResponse>>, INoCacheInvalidation;
