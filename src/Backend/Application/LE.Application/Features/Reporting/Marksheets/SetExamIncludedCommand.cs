using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Reporting.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Reporting.Marksheets.Dtos;
using MediatR;

namespace LE.Application.Features.Reporting.Marksheets;

/// <summary>Counts an exam towards the results, or leaves it out.</summary>
public sealed record SetExamIncludedCommand(ReportingActor Actor, Guid OfferingId, Guid ExamId, SetExamIncludedRequest Request)
    : IRequest<AppResponse<MarksheetResponse>>, INoCacheInvalidation;
