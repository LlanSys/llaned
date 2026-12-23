using LE.Domain.Features.Shared.Contracts;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Shared.Payments.Dtos;

using LE.SharedKernel.Extensions;
using MediatR;
using LE.Domain.Features.Shared.Payments.Entities;
using System.Collections.ObjectModel;

namespace LE.Application.Features.Shared.Payments.QueryHandlers;

internal sealed class GetPaymentHistoryHandler(ISharedUnitOfWork sharedUnitOfWork)
    : IRequestHandler<GetPaymentHistoryQuery, AppResponse<PagedResponse<PaymentHistoryItemResponse, Guid>>>
{
    public async Task<AppResponse<PagedResponse<PaymentHistoryItemResponse, Guid>>> Handle(
        GetPaymentHistoryQuery request,
        CancellationToken cancellationToken)
    {
        var pageSize = Math.Clamp(request.PageSize, 1, ListPaging.MaxPageSize);
        var repository = sharedUnitOfWork.PaymentRecordRepository;

        IQueryable<PaymentRecord> Filtered(IQueryable<PaymentRecord> query)
        {
            var filtered = query.Where(record =>
                (string.IsNullOrWhiteSpace(request.Provider) || record.Provider == request.Provider) &&
                (!request.ExactAmount.HasValue || record.Amount.Amount == request.ExactAmount.Value) &&
                (!request.MinAmount.HasValue || record.Amount.Amount >= request.MinAmount.Value) &&
                (!request.MaxAmount.HasValue || record.Amount.Amount <= request.MaxAmount.Value) &&
                (!request.StartDate.HasValue || record.CreatedAt >= request.StartDate.Value) &&
                (!request.EndDate.HasValue || record.CreatedAt <= request.EndDate.Value) &&
                (!request.Status.HasValue || record.Status == request.Status.Value));

            return string.IsNullOrWhiteSpace(request.SearchTerm)
                ? filtered
                : repository.WhereAnyContains(filtered, request.SearchTerm.Trim(), record => record.CustomerReference, record => record.ProviderReference);
        }

        var totalCount = await repository.CountAsync(Filtered, cancellationToken).ConfigureAwait(false);

        var cursorRecord = request.Cursor.HasValue
            ? await repository.FindByIdAsync(request.Cursor.Value, cancellationToken).ConfigureAwait(false)
            : null;

        var records = await repository.ListAsync(
            query =>
            {
                var q = Filtered(query)
                             .OrderByDescending(record => record.CreatedAt)
                             .ThenByDescending(record => record.Id);

                if (cursorRecord != null)
                {
                    q = (IOrderedQueryable<PaymentRecord>)q.Where(record =>
                        record.CreatedAt < cursorRecord.CreatedAt ||
                        (record.CreatedAt == cursorRecord.CreatedAt && record.Id.CompareTo(cursorRecord.Id) < 0));
                }

                return q.Take(pageSize + 1);
            },
            cancellationToken).ConfigureAwait(false);

        var hasNextPage = records.Count > pageSize;
        if (hasNextPage)
        {
            records.RemoveAt(records.Count - 1);
        }

        var items = records
            .Select(record => new PaymentHistoryItemResponse(
                record.Id,
                record.CustomerReference,
                record.Provider,
                record.Amount.Amount,
                record.Amount.Currency,
                record.Description,
                record.Status.ToString(),
                record.CheckoutUrl ?? string.Empty,
                record.CreatedAt,
                record.UpdatedAt))
            .ToArray();

        var isFirstPage = !request.Cursor.HasValue;
        var nextCursor = hasNextPage ? records[^1].Id : (Guid?)null;

        var response = new PagedResponse<PaymentHistoryItemResponse, Guid>(
            new Collection<PaymentHistoryItemResponse>(items),
            totalCount,
            1,
            pageSize,
            isFirstPage,
            nextCursor ?? Guid.Empty);

        return AppResponses.Success(response);
    }
}
