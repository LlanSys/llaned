using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.IAM.Users.Dtos;

namespace LE.Application.Features.IAM.Users.Contracts.Interfaces;

public interface IExternalIdentityConnection
{
    Task<AppResponse<string>> StartAsync(ConnectExternalIdentityRequest request, CancellationToken cancellationToken);
    Task<AppResponse<bool>> ConnectAsync(string ticket, string provider, string providerKey, CancellationToken cancellationToken);
}
