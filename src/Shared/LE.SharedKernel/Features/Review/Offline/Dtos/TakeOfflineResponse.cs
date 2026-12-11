namespace LE.SharedKernel.Features.Review.Offline.Dtos;

/// <summary>The new offline copy and the one-time code the offline app exchanges for its device token within a minute.</summary>
public sealed record TakeOfflineResponse(Guid CheckoutId, Guid BatchReviewId, string Code, DateTimeOffset CodeExpiresAt, DateTimeOffset ExpiresAt);
