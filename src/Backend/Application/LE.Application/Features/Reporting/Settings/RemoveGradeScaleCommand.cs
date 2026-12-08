using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Reporting.Settings.Dtos;
using MediatR;

namespace LE.Application.Features.Reporting.Settings;

/// <summary>Puts a level back on its starting scale, or a programme back on its level's.</summary>
public sealed record RemoveGradeScaleCommand(Guid Id) : IRequest<AppResponse<ReportingSettingsResponse>>, INoCacheInvalidation;
