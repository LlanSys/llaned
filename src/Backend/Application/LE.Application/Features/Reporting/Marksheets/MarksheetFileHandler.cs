using System.Text.Json;
using LE.Application.Features.Reporting.Common;
using LE.Application.Features.Reporting.Contracts;
using LE.Domain.Features.Reporting.Contracts;
using LE.Domain.Shared.Contracts.Common;
using LE.Domain.Shared.Contracts.Settings;
using LE.SharedKernel.Dtos.Common;
using MediatR;

namespace LE.Application.Features.Reporting.Marksheets;

internal sealed class MarksheetFileHandler(
    IReportingUnitOfWork unit,
    ISender sender,
    ICurrentTenantProvider tenant,
    IOrgSettingsProvider settings,
    IMarksheetPdfRenderer pdf,
    ISpreadsheetWriter spreadsheets)
    : IRequestHandler<GetMarksheetFileQuery, AppResponse<MarksheetFile>>
{
    public Task<AppResponse<MarksheetFile>> Handle(GetMarksheetFileQuery request, CancellationToken cancellationToken)
    {
        return ReportingOutcome.RunAsync(async () =>
        {
            var offering = await MarksheetHandler.OfferingAsync(sender, request.Actor, request.OfferingId, cancellationToken).ConfigureAwait(false);

            if (offering is null)
            {
                return AppResponses.NotFound<MarksheetFile>(MarksheetHandler.NotFound);
            }

            if (request is { Format: MarksheetFileFormat.Csv, Version: null })
            {
                return AppResponses.Failure<MarksheetFile>("Issue the marksheet first. The file for the university system uses issued marks only.");
            }

            MarksheetDocument document;

            if (request.Version is { } version)
            {
                var issued = await unit.Issued.FirstOrDefaultAsync(item => item.CourseOfferingId == request.OfferingId && item.Version == version, cancellationToken)
                    .ConfigureAwait(false);

                if (issued is null || JsonSerializer.Deserialize<MarksheetContent>(issued.ContentJson) is not { } content)
                {
                    return AppResponses.NotFound<MarksheetFile>(MarksheetHandler.NotFound);
                }

                document = new MarksheetDocument(content, version, await ReportingFiles.DateAsync(settings, issued.IssuedAt, cancellationToken).ConfigureAwait(false));
            }
            else
            {
                var draft = await MarksheetBuilder.BuildAsync(unit, sender, offering, tenant.TenantId, cancellationToken).ConfigureAwait(false);
                document = new MarksheetDocument(draft.Content, null, null);
            }

            return AppResponses.Success(Render(document, request.Format));
        });
    }

    private MarksheetFile Render(MarksheetDocument document, MarksheetFileFormat format)
    {
        var header = document.Content.Header;
        var name = ReportingFiles.Name($"{header.CourseCode}-{header.TermName}-{header.GroupCode}-" + (document.Version is { } version ? $"v{version}" : "draft"));

        return format switch
        {
            MarksheetFileFormat.Pdf => new MarksheetFile(pdf.Render(document), ReportingFiles.Pdf, name + ".pdf"),
            MarksheetFileFormat.Xlsx => new MarksheetFile(spreadsheets.Write(MarksheetTables.Workbook(document)),
                ReportingFiles.Xlsx, name + ".xlsx"),
            MarksheetFileFormat.Csv => new MarksheetFile(MarksheetTables.Csv(document), ReportingFiles.Csv, name + ".csv"),
            _ => throw new ArgumentOutOfRangeException(nameof(format), format, "Unsupported marksheet format.")
        };
    }
}
