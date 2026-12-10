using System.Text.Json;
using LE.Application.Features.AcademicRegistry.Reporting;
using LE.Application.Features.ControlPlane.Tenants.Queries;
using LE.Application.Features.Reporting.Common;
using LE.Application.Features.Reporting.Contracts;
using LE.Application.Features.Reporting.Marksheets;
using LE.Domain.Features.Reporting.Contracts;
using LE.Domain.Shared.Contracts.Common;
using LE.Domain.Shared.Contracts.Settings;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Reporting.Reports.Dtos;
using MediatR;

namespace LE.Application.Features.Reporting.Reports;

/// <summary>Reports across courses: consolidated marksheets and transcripts. Only for users who may see every course.</summary>
internal sealed class ReportHandler(
    IReportingUnitOfWork unit,
    ISender sender,
    ICurrentTenantProvider tenant,
    IOrgSettingsProvider settings,
    TimeProvider clock,
    IReportPdfRenderer pdf,
    ISpreadsheetWriter spreadsheets)
    : IRequestHandler<GetReportChoicesQuery, AppResponse<ReportChoicesResponse>>,
        IRequestHandler<FindReportStudentsQuery, AppResponse<IReadOnlyList<ReportStudentResponse>>>,
        IRequestHandler<GetConsolidatedMarksheetQuery, AppResponse<MarksheetFile>>,
        IRequestHandler<GetTranscriptQuery, AppResponse<MarksheetFile>>
{
    private const int MinSearchLength = 2;
    private const int MaxStudents = 25;

    public async Task<AppResponse<ReportChoicesResponse>> Handle(GetReportChoicesQuery request, CancellationToken cancellationToken)
    {
        if (!request.Actor.ManageAll)
        {
            return AppResponses.Success(new ReportChoicesResponse(false, [], []));
        }

        var choices = await sender.Send(new GetReportChoicesForReportingQuery(), cancellationToken).ConfigureAwait(false);
        return choices is { IsSuccess: true, Data: { } data }
            ? AppResponses.Success(new ReportChoicesResponse(true,
                data.Programmes.Select(item => new ReportChoiceResponse(item.Id, $"{item.Code} · {item.Name}")).ToList(),
                data.Terms.Select(item => new ReportChoiceResponse(item.Id, item.Name)).ToList()))
            : AppResponses.Failure<ReportChoicesResponse>("The reports could not be loaded.");
    }

    public async Task<AppResponse<IReadOnlyList<ReportStudentResponse>>> Handle(FindReportStudentsQuery request, CancellationToken cancellationToken)
    {
        if (!request.Actor.ManageAll)
        {
            return Forbidden<IReadOnlyList<ReportStudentResponse>>();
        }

        var search = request.Search?.Trim() ?? string.Empty;
        IReadOnlyList<ReportStudentResponse> result = [];

        if (search.Length >= MinSearchLength)
        {
            var students = await sender.Send(new FindStudentsForReportingQuery(search, MaxStudents), cancellationToken).ConfigureAwait(false);

            if (!students.IsSuccess || students.Data is null)
            {
                return AppResponses.Failure<IReadOnlyList<ReportStudentResponse>>("The students could not be loaded.");
            }

            result = students.Data.Select(item => new ReportStudentResponse(item.StudentId, item.RegistrationNumber, item.FullName, item.ProgrammeName)).ToList();
        }

        return AppResponses.Success(result);
    }

    public async Task<AppResponse<MarksheetFile>> Handle(GetConsolidatedMarksheetQuery request, CancellationToken cancellationToken)
    {
        if (!request.Actor.ManageAll)
        {
            return Forbidden<MarksheetFile>();
        }

        var term = await sender.Send(new GetProgrammeTermForReportingQuery(request.ProgrammeId, request.TermId), cancellationToken).ConfigureAwait(false);

        if (!term.IsSuccess || term.Data is null)
        {
            return AppResponses.NotFound<MarksheetFile>("Programme or term not found.");
        }

        var issued = await IssuedAsync(term.Data.Enrollments.Select(item => item.OfferingId).Distinct().ToList(), cancellationToken).ConfigureAwait(false);
        var sheet = new ConsolidatedMarksheet(term.Data, issued);

        if (!sheet.HasResults)
        {
            return AppResponses.Failure<MarksheetFile>("No results have been issued for this programme and term.");
        }

        var (university, today) = await HeadingAsync(cancellationToken).ConfigureAwait(false);
        var name = ReportingFiles.Name($"{term.Data.ProgrammeCode}-{term.Data.TermName}-consolidated");
        return AppResponses.Success(request.Format switch
        {
            MarksheetFileFormat.Pdf => new MarksheetFile(pdf.Render(sheet.Document(university, today)), ReportingFiles.Pdf, name + ".pdf"),
            MarksheetFileFormat.Xlsx => new MarksheetFile(spreadsheets.Write(sheet.Workbook(university, today)), ReportingFiles.Xlsx, name + ".xlsx"),
            _ => throw new ArgumentOutOfRangeException(nameof(request), request.Format, "Unsupported consolidated marksheet format.")
        });
    }

    public async Task<AppResponse<MarksheetFile>> Handle(GetTranscriptQuery request, CancellationToken cancellationToken)
    {
        if (!request.Actor.ManageAll)
        {
            return Forbidden<MarksheetFile>();
        }

        var student = await sender.Send(new GetStudentRecordForReportingQuery(request.StudentId), cancellationToken).ConfigureAwait(false);

        if (!student.IsSuccess || student.Data is null)
        {
            return AppResponses.NotFound<MarksheetFile>("Student not found.");
        }

        var issued = await IssuedAsync(student.Data.Courses.Select(item => item.OfferingId).ToList(), cancellationToken).ConfigureAwait(false);
        var (university, today) = await HeadingAsync(cancellationToken).ConfigureAwait(false);
        var document = Transcript.Document(student.Data, issued, request.GradesOnly, university, today);

        return document is null
            ? AppResponses.Failure<MarksheetFile>("No results have been issued for this student.")
            : AppResponses.Success(new MarksheetFile(pdf.Render(document), ReportingFiles.Pdf, ReportingFiles.Name($"{student.Data.RegistrationNumber}-transcript") + ".pdf"));
    }

    /// <summary>Each offering's latest issued marksheet.</summary>
    private async Task<List<IssuedResults>> IssuedAsync(List<Guid> offeringIds, CancellationToken cancellationToken)
    {
        var latest = await unit.Issued.ListAsync(query => query.Where(item => offeringIds.Contains(item.CourseOfferingId)
            && !query.Any(newer => newer.CourseOfferingId == item.CourseOfferingId && newer.Version > item.Version)), cancellationToken).ConfigureAwait(false);

        return latest.ConvertAll(item => new IssuedResults(item.CourseOfferingId, item.IssuedAt,
            JsonSerializer.Deserialize<MarksheetContent>(item.ContentJson) ?? throw new InvalidOperationException("An issued marksheet has no content.")));
    }

    private async Task<(string University, string Today)> HeadingAsync(CancellationToken cancellationToken)
    {
        var workspace = await sender.Send(new ResolveWorkspaceQuery(null, tenant.TenantId), cancellationToken).ConfigureAwait(false);
        return (workspace.Data?.Name ?? string.Empty, await ReportingFiles.DateAsync(settings, clock.GetUtcNow(), cancellationToken).ConfigureAwait(false));
    }

    private static AppResponse<T> Forbidden<T>()
    {
        return AppResponses.Failure<T>(AppError.Forbidden("Only an exams officer can do this."));
    }
}
