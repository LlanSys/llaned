using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.Reporting.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Reporting.Marksheets.Dtos;
using MediatR;

namespace LE.Application.Features.Reporting.Marksheets;

/// <summary>Keeps a numbered, unchangeable copy of the results.</summary>
public sealed record IssueMarksheetCommand(ReportingActor Actor, Guid OfferingId, IssueMarksheetRequest Request)
    : IRequest<AppResponse<MarksheetResponse>>, INoCacheInvalidation;
