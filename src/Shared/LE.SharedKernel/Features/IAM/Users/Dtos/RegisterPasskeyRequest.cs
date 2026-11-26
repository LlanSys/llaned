using System.Text.Json;

namespace LE.SharedKernel.Features.IAM.Users.Dtos;

public sealed record RegisterPasskeyRequest(JsonElement AttestationResponse);
