using System;

namespace LE.SharedKernel.Features.ControlPlane.Auditing.Dtos;

public record EndImpersonationRequest(Guid ImpersonationRecordId);
