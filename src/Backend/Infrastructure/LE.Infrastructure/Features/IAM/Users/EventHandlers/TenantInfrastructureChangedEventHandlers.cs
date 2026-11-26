using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using LE.Application.Features.IAM.Users.Contracts.Interfaces;
using LE.Domain.Features.ControlPlane.Tenants.Events;
using LE.Domain.Features.IAM.Contracts;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using LE.Infrastructure.Logging;

namespace LE.Infrastructure.Features.IAM.Users.EventHandlers;

internal sealed class TenantInfrastructureChangedEventHandlers :
    INotificationHandler<TenantStampChangedDomainEvent>,
    INotificationHandler<TenantModuleRevokedDomainEvent>
{
    private readonly IIamUnitOfWork _iamUnitOfWork;
    private readonly ISessionService _sessionService;
    private readonly ILogger<TenantInfrastructureChangedEventHandlers> _logger;

    public TenantInfrastructureChangedEventHandlers(
        IIamUnitOfWork iamUnitOfWork,
        ISessionService sessionService,
        ILogger<TenantInfrastructureChangedEventHandlers> logger)
    {
        _iamUnitOfWork = iamUnitOfWork;
        _sessionService = sessionService;
        _logger = logger;
    }

    public async Task Handle(TenantStampChangedDomainEvent notification, CancellationToken cancellationToken)
    {
        ControlPlaneLogDefinitions.LogTenantStampChangedRevokingSessions(_logger, notification.TenantId);
        await RevokeAllTenantSessionsAsync(notification.TenantId, cancellationToken);
    }

    public async Task Handle(TenantModuleRevokedDomainEvent notification, CancellationToken cancellationToken)
    {
        ControlPlaneLogDefinitions.LogTenantModuleRevokedRevokingSessions(_logger, notification.TenantId, notification.ModuleKey);
        await RevokeAllTenantSessionsAsync(notification.TenantId, cancellationToken);
    }

    private async Task RevokeAllTenantSessionsAsync(Guid tenantId, CancellationToken cancellationToken)
    {
        var users = await _iamUnitOfWork.UserRepository.FindAll()
            .Where(u => u.TenantId == tenantId && u.IsActive)
            .Select(u => u.Id)
            .ToListAsync(cancellationToken);

        foreach (var userId in users)
        {
            await _sessionService.RevokeAllUserSessionsAsync(userId, null, cancellationToken);
        }
    }
}
