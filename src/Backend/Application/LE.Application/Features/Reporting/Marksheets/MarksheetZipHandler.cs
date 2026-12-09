using LE.Application.Features.Reporting.Common;
using LE.Application.Features.Reporting.Contracts;
using LE.Domain.Features.Reporting.Contracts;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.Reporting.Marksheets;

internal sealed class MarksheetZipHandler(IReportingUnitOfWork unit, ISender sender, IZipWriter zip)
    : IRequestHandler<GetMarksheetZipQuery, AppResponse<MarksheetFile>>
{
    public async Task<AppResponse<MarksheetFile>> Handle(GetMarksheetZipQuery request, CancellationToken cancellationToken)
    {
        var ids = request.OfferingIds.Distinct().ToList();

        if (ids.Count is 0 or > GetMarksheetZipQuery.MaxOfferings)
        {
            return AppResponses.Failure<MarksheetFile>($"Choose between 1 and {GetMarksheetZipQuery.MaxOfferings} marksheets.");
        }

        var versions = (await unit.Issued.ListAsync(query => query.Where(item => ids.Contains(item.CourseOfferingId))
            .Select(item => new { item.CourseOfferingId, item.Version }), cancellationToken).ConfigureAwait(false))
            .GroupBy(item => item.CourseOfferingId)
            .ToDictionary(group => group.Key, group => group.Max(item => item.Version));

        var items = new List<ZipItem>(ids.Count);
        var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var id in ids)
        {
            // Nothing issued answers the same as a marksheet the user may not see. The file query checks that they may.
            var response = versions.TryGetValue(id, out var version)
                ? await sender.Send(new GetMarksheetFileQuery(request.Actor, id, request.Format, version), cancellationToken).ConfigureAwait(false)
                : AppResponses.NotFound<MarksheetFile>(MarksheetHandler.NotFound);

            if (response is not { IsSuccess: true, Data: { } file })
            {
                return response;
            }

            items.Add(new ZipItem(Unique(names, file.FileName), file.Content));
        }

        return AppResponses.Success(new MarksheetFile(await zip.WriteAsync(items, cancellationToken).ConfigureAwait(false), ReportingFiles.Zip, "marksheets.zip"));
    }

    private static string Unique(HashSet<string> names, string name)
    {
        var candidate = name;

        for (var copy = 2; !names.Add(candidate); copy++)
        {
            candidate = $"{Path.GetFileNameWithoutExtension(name)}-{copy}{Path.GetExtension(name)}";
        }

        return candidate;
    }
}
