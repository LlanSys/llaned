using LE.Application.Contracts.Interfaces.Common;
using LE.Application.Utilities;
using LE.Domain.Features.IAM.Contracts;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.IAM.ReferenceData.Dtos;
using MediatR;
using Microsoft.Extensions.Logging;

namespace LE.Application.Features.IAM.ReferenceData.Queries;


public sealed record GetReferenceCatalogQuery(string CatalogType)
    : IRequest<AppResponse<IReadOnlyList<ReferenceCatalogItemResponse>>>, ICachableRequest
{
    public bool BypassCache => true;
    public string CacheGroup => "iam-reference-data";
    public string Discriminator => CacheKeys.Discriminator(new { CatalogType });
    public string? CacheUserId => null;
    public bool IsVersioned => true;
}
