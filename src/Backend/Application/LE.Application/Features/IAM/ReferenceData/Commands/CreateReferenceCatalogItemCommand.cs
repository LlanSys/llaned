using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Features.IAM.ReferenceData.Mappings;
using LE.Application.Utilities;
using LE.Domain.Features.IAM.Contracts;
using LE.Domain.Features.IAM.ReferenceData.Entities;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.IAM.ReferenceData.Dtos;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LE.Application.Features.IAM.ReferenceData.Commands;


public sealed record CreateReferenceCatalogItemCommand(string CatalogType, ReferenceCatalogItemRequest Request, string UserId)
    : IRequest<AppResponse<ReferenceCatalogItemResponse>>, ICacheInvalidatorRequest
{
    public IReadOnlyList<string> GroupVersionKeysToInvalidate => [CacheKeys.GroupVersion("iam-reference-data")];
}
