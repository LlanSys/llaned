using System;

namespace LE.SharedKernel.Features.ControlPlane.Auditing.Dtos;

public record ImpersonationRecordResponse(
    Guid Id,
    string ActorId,
    string ActorName,
    Guid TargetTenantId,
    string TargetTenantName,
    string Reason,
    DateTimeOffset StartTime,
    DateTimeOffset ExpiryTime,
    string Status);
