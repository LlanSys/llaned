using System;
using System.Text.Json;

namespace LE.SharedKernel.Features.IAM.Users.Dtos;

public record PasskeyLoginOptionsResponse(
    JsonElement Options,
    Guid CorrelationId);
