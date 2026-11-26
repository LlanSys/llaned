using MediatR;
using LE.SharedKernel.Dtos.Common;
using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Utilities;
namespace LE.Application.Features.IAM.Menus.Commands;
public sealed record ResetNavigationOverrideCommand(string PageKey) : IRequest<AppResponse<bool>>, ICacheInvalidatorRequest
{
    public IReadOnlyList<string> GroupVersionKeysToInvalidate => [CacheKeys.GroupVersion("menus")];
}
