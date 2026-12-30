namespace LE.SharedKernel.Features.Shared.Notifications.Dtos;

public sealed record EmailAttachment(string FileName, string ContentType, byte[] Content);
