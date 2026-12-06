using LE.Application.Contracts.Interfaces.Common;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane.Tenants.Dtos;
using MediatR;
using System;

namespace LE.Application.Features.ControlPlane.Tenants.Commands;

public record ApproveTenantCommand(Guid TenantId, string? EvidenceReference, bool Retry = false) : IRequest<AppResponse<TenantResponse>>, INoCacheInvalidation;
