namespace LE.SharedKernel.Features.Grading.Runs.Dtos;

/// <summary>How many graded scripts scored within a percentage band (From inclusive, To exclusive except for 100).</summary>
public sealed record MarkBucketResponse(string Label, decimal From, decimal To, int Count);
