namespace LE.SharedKernel.Features.Review.Batches.Dtos;

/// <summary>A page of a batch review's history, newest first.</summary>
public sealed record ReviewHistoryResponse(IReadOnlyList<ReviewActionResponse> Items, int Page, int PageSize, int TotalRecords);
