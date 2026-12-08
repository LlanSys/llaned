using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Reporting.Settings.Dtos;
using MediatR;

namespace LE.Application.Features.Reporting.Settings;

public sealed record SaveWeightingCommand(SaveWeightingRequest Request) : IRequest<AppResponse<ReportingSettingsResponse>>, INoCacheInvalidation;
