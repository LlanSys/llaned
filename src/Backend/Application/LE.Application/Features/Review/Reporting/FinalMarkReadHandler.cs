using LE.Domain.Features.Review.Batches.Enums;
using LE.Domain.Features.Review.Contracts;
using LE.Domain.Features.Review.Scripts.Enums;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.Review.Reporting;

internal sealed class FinalMarkReadHandler(IReviewUnitOfWork unit) : IRequestHandler<GetFinalMarksForOfferingQuery, AppResponse<IReadOnlyList<FinalMark>>>
{
    public async Task<AppResponse<IReadOnlyList<FinalMark>>> Handle(GetFinalMarksForOfferingQuery request, CancellationToken cancellationToken)
    {
        var exams = (await unit.Batches.ListAsync(query => query
            .Where(review => review.CourseOfferingId == request.OfferingId
                && (review.Status == BatchReviewStatus.Final || review.Status == BatchReviewStatus.Released))
            .Select(review => new { review.Id, review.ExamId }), cancellationToken).ConfigureAwait(false))
            .ToDictionary(review => review.Id, review => review.ExamId);

        var reviewIds = exams.Keys.ToList();

        var scripts = await unit.Scripts.ListAsync(query => query
            .Where(script => reviewIds.Contains(script.BatchReviewId) && !script.IsExcluded && script.Status == ScriptReviewStatus.Approved)
            .Select(script => new { script.BatchReviewId, script.StudentId, script.TotalMarks, script.MaxMarks }), cancellationToken).ConfigureAwait(false);

        IReadOnlyList<FinalMark> marks = scripts.Select(script => new FinalMark(script.StudentId, exams[script.BatchReviewId], script.TotalMarks, script.MaxMarks)).ToList();
        return AppResponses.Success(marks);
    }
}
