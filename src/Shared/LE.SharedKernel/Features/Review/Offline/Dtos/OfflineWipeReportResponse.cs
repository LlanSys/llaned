namespace LE.SharedKernel.Features.Review.Offline.Dtos;

/// <summary>The device whose copies were ended, and how many copies this report ended; 0 when an earlier report already did.</summary>
public sealed record OfflineWipeReportResponse(Guid DeviceId, int Ended);
