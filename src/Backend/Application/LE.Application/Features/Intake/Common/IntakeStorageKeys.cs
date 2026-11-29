namespace LE.Application.Features.Intake.Common;

/// <summary>Opaque storage keys for script originals and review images. Keys never contain names or file names.</summary>
public static class IntakeStorageKeys
{
    public static string Original(Guid tenantId, Guid batchId, Guid scriptId)
    {
        return $"intake/{tenantId:N}/{batchId:N}/{scriptId:N}/original.pdf";
    }

    public static string PageImage(Guid tenantId, Guid batchId, Guid scriptId, int page)
    {
        return $"intake/{tenantId:N}/{batchId:N}/{scriptId:N}/page-{page:D3}.png";
    }

    /// <summary>The workspace part of a booklet QR (first eight hex digits of the tenant id), as the booklet renderer prints it.</summary>
    public static string TenantShort(Guid tenantId)
    {
        return tenantId.ToString("N")[..8];
    }
}
