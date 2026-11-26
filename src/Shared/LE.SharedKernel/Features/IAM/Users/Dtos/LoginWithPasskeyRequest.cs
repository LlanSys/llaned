using System.Text.Json;

namespace LE.SharedKernel.Features.IAM.Users.Dtos;

public sealed record LoginWithPasskeyRequest(string? Username, Guid CorrelationId, JsonElement AssertionResponse);
