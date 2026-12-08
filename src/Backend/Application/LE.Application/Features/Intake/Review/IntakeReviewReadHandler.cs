using LE.Domain.Features.Intake.Contracts;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.Intake.Review;

/// <summary>Serves the named batch reads that Review uses.</summary>
internal sealed class IntakeReviewReadHandler(IIntakeUnitOfWork unit)
    : IRequestHandler<GetBatchSittingsQuery, AppResponse<IReadOnlyList<BatchSitting>>>
{
    public async Task<AppResponse<IReadOnlyList<BatchSitting>>> Handle(GetBatchSittingsQuery request, CancellationToken cancellationToken)
    {
        var ids = request.BatchIds.Distinct().ToList();
        IReadOnlyList<BatchSitting> sittings = (await unit.Batches.ListAsync(query => query.Where(batch => ids.Contains(batch.Id)), cancellationToken)
            .ConfigureAwait(false))
            .Select(batch => new BatchSitting(batch.Id, batch.Source.ToString(), batch.SittingDate, batch.Venue, batch.DueAt)).ToList();

        return AppResponses.Success(sittings);
    }
}
