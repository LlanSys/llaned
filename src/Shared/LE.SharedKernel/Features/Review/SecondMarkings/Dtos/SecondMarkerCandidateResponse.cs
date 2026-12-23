namespace LE.SharedKernel.Features.Review.SecondMarkings.Dtos;

/// <summary>A lecturer on the course who could be second or third marker. MarkedFirst means they worked on the first marks, so they cannot.</summary>
public sealed record SecondMarkerCandidateResponse(string UserId, string Role, bool MarkedFirst);
