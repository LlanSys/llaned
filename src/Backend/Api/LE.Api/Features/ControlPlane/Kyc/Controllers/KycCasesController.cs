using Asp.Versioning;
using LE.SharedKernel.Dtos.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using LE.Api.Common.Authorization;
using LE.Api.Common.Controllers;
using LE.Application.Features.ControlPlane.Kyc.Contracts;
using LE.SharedKernel.Features.ControlPlane;

namespace LE.Api.Features.ControlPlane.Kyc.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/control-plane/kyc/cases")]
[Authorize]
[RequirePermission(PlatformPermissions.ViewKyc)]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class KycCasesController(IKycEvidenceService evidence) : BaseController
{
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken cancellationToken, [FromQuery] string? search = null, [FromQuery] int page = 0,
        [FromQuery] int pageSize = ListPaging.DefaultPageSize)
    {
        return HandleResponse(await evidence.CasesAsync(search, page, pageSize, cancellationToken).ConfigureAwait(false));
    }
}
