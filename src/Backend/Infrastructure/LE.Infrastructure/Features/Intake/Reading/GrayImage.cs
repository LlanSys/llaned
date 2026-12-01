namespace LE.Infrastructure.Features.Intake.Reading;

/// <summary>An 8-bit greyscale raster: one byte per pixel, row by row.</summary>
internal sealed record GrayImage(byte[] Pixels, int Width, int Height);
