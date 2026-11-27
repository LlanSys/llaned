using Asp.Versioning;
using LE.Api.Common.Authorization;
using LE.Api.Common.Controllers;
using LE.Application.Features.AcademicRegistry.Terms;
using LE.SharedKernel.Features.AcademicRegistry;
using LE.SharedKernel.Features.AcademicRegistry.Terms.Dtos;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LE.Api.Features.AcademicRegistry.Terms.Controllers;

[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/academic-registry/terms")]
[ApiController]
[Authorize]
[RequireModule(AcademicRegistryAccess.ModuleKey, AcademicRegistryAccess.TermsPage)]
public sealed class TermsController(ISender sender) : BaseController
{
    [HttpGet]
    [RequirePermission(AcademicRegistryAccess.ViewStructure)]
    public async Task<IActionResult> List(CancellationToken ct, [FromQuery] int page = 1, [FromQuery] int pageSize = 25,
        [FromQuery] string? search = null, [FromQuery] string? status = null)
    {
        return HandleResponse(await sender.Send(new GetTermsQuery(page, pageSize, search, status), ct).ConfigureAwait(false));
    }

    [HttpPost]
    [RequirePermission(AcademicRegistryAccess.ManageStructure)]
    public async Task<IActionResult> Create([FromBody] TermRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new CreateTermCommand(request), ct).ConfigureAwait(false));
    }

    [HttpPut("{id:guid}")]
    [RequirePermission(AcademicRegistryAccess.ManageStructure)]
    public async Task<IActionResult> Update(Guid id, [FromBody] TermRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new UpdateTermCommand(id, request), ct).ConfigureAwait(false));
    }

    [HttpPost("{id:guid}/activate")]
    [RequirePermission(AcademicRegistryAccess.ManageStructure)]
    public async Task<IActionResult> Activate(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new ActivateTermCommand(id), ct).ConfigureAwait(false));
    }

    [HttpPost("{id:guid}/close")]
    [RequirePermission(AcademicRegistryAccess.ManageStructure)]
    public async Task<IActionResult> Close(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new CloseTermCommand(id), ct).ConfigureAwait(false));
    }
}
