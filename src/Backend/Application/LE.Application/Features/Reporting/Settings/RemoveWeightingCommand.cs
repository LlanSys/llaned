using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Reporting.Settings.Dtos;
using MediatR;

namespace LE.Application.Features.Reporting.Settings;

/// <summary>Puts a course or offering back on the weights above it.</summary>
public sealed record RemoveWeightingCommand(Guid Id) : IRequest<AppResponse<ReportingSettingsResponse>>, INoCacheInvalidation;
