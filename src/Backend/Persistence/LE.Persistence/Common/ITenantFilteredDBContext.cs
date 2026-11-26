namespace LE.Persistence.Common;

internal interface ITenantFilteredDBContext
{
    Guid CurrentTenantId { get; }
}
