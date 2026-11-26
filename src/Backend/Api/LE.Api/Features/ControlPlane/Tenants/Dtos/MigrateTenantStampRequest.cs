using System;

namespace LE.Api.Features.ControlPlane.Tenants.Dtos;

public record MigrateTenantStampRequest(
    Guid NewDeploymentStampId,
    string NewDatabaseConnectionString,
    string? NewClientOrigin = null);
