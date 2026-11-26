using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using LE.Application.Features.ControlPlane.Demo;
using LE.Application.Features.ControlPlane.Tenants.Contracts;
using LE.Application.Features.IAM.Users.Contracts.Interfaces;
using LE.Domain.Features.ControlPlane.Contracts;
using LE.Domain.Features.IAM.Contracts;
using LE.Infrastructure.Contracts.Implementations.Common;
using LE.Persistence.Features.IAM.DataContext;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane.Demo;
namespace LE.Infrastructure.Features.ControlPlane.Demo;
internal sealed class ResetDemoHandler(IControlPlaneUnitOfWork plane,IServiceScopeFactory scopes,ITenantWorkspaceProvisioner provisioner, TimeProvider timeProvider) : IRequestHandler<ResetDemoCommand,AppResponse<bool>>
{
 public async Task<AppResponse<bool>> Handle(ResetDemoCommand request,CancellationToken ct) {
  var demo=await plane.Tenants.FindByIdAsync(DemoWorkspace.TenantId,ct).ConfigureAwait(false);
  if(demo is null || !demo.IsDemo || demo.Identifier!=DemoWorkspace.Identifier) return AppResponses.Failure<bool>("The reserved demo workspace was not found.");
  await using var scope=scopes.CreateAsyncScope();scope.ServiceProvider.GetRequiredService<WorkspaceTenantOverride>().TenantId=demo.Id;
  var context=scope.ServiceProvider.GetRequiredService<IamDBContext>();var sessions=scope.ServiceProvider.GetRequiredService<ISessionService>();
  var unit=scope.ServiceProvider.GetRequiredService<IIamUnitOfWork>();
  foreach(var id in await context.Users.Select(x=>x.Id).ToListAsync(ct).ConfigureAwait(false)) {
   await sessions.RevokeAllUserSessionsAsync(id,cancellationToken:ct).ConfigureAwait(false);
   await unit.TokenRepository.RevokeAllUserTokensAsync(id,"Demo reset").ConfigureAwait(false);
  }
  await unit.CompleteAsync(ct).ConfigureAwait(false);
  var fixtures=scope.ServiceProvider.GetServices<IDemoFixture>().ToArray();
  foreach(var fixture in fixtures) await fixture.ResetAsync(ct).ConfigureAwait(false);
  demo.DemoFixtureVersion=fixtures.Select(x=>x.Version).DefaultIfEmpty(1).Max();demo.DemoResetAt=timeProvider.GetUtcNow();demo.UpdatedBy=request.ActorId;
  await plane.CompleteAsync(ct).ConfigureAwait(false);
  var prepared=await provisioner.InitializeAsync(demo.Id,null,request.ActorId,ct).ConfigureAwait(false);
  return prepared.IsSuccess ? AppResponses.Success(true) : AppResponses.Failure<bool>(prepared.Message ?? "Demo setup failed.");
 }
}
