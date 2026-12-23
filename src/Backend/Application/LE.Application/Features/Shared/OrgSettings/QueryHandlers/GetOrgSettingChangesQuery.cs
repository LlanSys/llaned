using System.Globalization;
using MediatR;
using LE.Application.Contracts.Interfaces.Common;
using LE.Domain.Features.Shared.Contracts;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.Shared.OrgSettings.Dtos;
namespace LE.Application.Features.Shared.OrgSettings.QueryHandlers;
public sealed record GetOrgSettingChangesQuery(int Page = 1, int PageSize = ListPaging.DefaultPageSize)
    : IRequest<AppResponse<OrgSettingChangePageResponse>>, ICachableRequest
{
    public string CacheGroup => "tenant-settings";
    public string Discriminator => string.Create(CultureInfo.InvariantCulture, $"catalogue-history-v2:{Page}:{PageSize}");
    public string? CacheUserId => null;
    public bool IsVersioned => true;
}
internal sealed class GetOrgSettingChangesHandler(ISharedUnitOfWork unit) : IRequestHandler<GetOrgSettingChangesQuery, AppResponse<OrgSettingChangePageResponse>>
{
    public async Task<AppResponse<OrgSettingChangePageResponse>> Handle(GetOrgSettingChangesQuery request, CancellationToken cancellationToken)
    {
        var total = await unit.OrgSettingRepository.CountChangesAsync(cancellationToken).ConfigureAwait(false);
        var position = ListPaging.Resolve(request.Page, request.PageSize, total);
        var rows = await unit.OrgSettingRepository.GetChangesAsync(position.Skip, position.PageSize, cancellationToken).ConfigureAwait(false);
        return AppResponses.Success(new OrgSettingChangePageResponse(rows.Select(row =>
            new OrgSettingChangeResponse(row.Key, row.PreviousValue, row.Value, row.Reset, row.CreatedBy, row.CreatedAt)).ToArray(), total, position.Page, position.PageSize));
    }
}
