using LE.Domain.Shared.Contracts.Common;

namespace LE.Infrastructure.Contracts.Implementations.Common;
internal sealed class WorkspaceTenantOverride : IWorkspaceTenantOverride { public Guid? TenantId { get; set; } }
