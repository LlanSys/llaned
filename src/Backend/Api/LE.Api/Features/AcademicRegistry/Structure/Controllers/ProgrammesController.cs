using Asp.Versioning;
using LE.Api.Common.Authorization;
using LE.Api.Common.Controllers;
using LE.Application.Features.AcademicRegistry.Programmes;
using LE.SharedKernel.Features.AcademicRegistry;
using LE.SharedKernel.Features.AcademicRegistry.Structure.Dtos;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LE.Api.Features.AcademicRegistry.Structure.Controllers;

[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/academic-registry/programmes")]
[ApiController]
[Authorize]
[RequireModule(AcademicRegistryAccess.ModuleKey, AcademicRegistryAccess.StructurePage)]
public sealed class ProgrammesController(ISender sender) : BaseController
{
    [HttpGet]
    [RequirePermission(AcademicRegistryAccess.ViewStructure)]
    public async Task<IActionResult> List(CancellationToken ct, [FromQuery] int page = 1, [FromQuery] int pageSize = 25,
        [FromQuery] string? search = null, [FromQuery] Guid? parentId = null)
    {
        return HandleResponse(await sender.Send(new GetProgrammesQuery(page, pageSize, search, parentId), ct).ConfigureAwait(false));
    }

    [HttpPost]
    [RequirePermission(AcademicRegistryAccess.ManageStructure)]
    public async Task<IActionResult> Create([FromBody] ProgrammeRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new CreateProgrammeCommand(request), ct).ConfigureAwait(false));
    }

    [HttpPut("{id:guid}")]
    [RequirePermission(AcademicRegistryAccess.ManageStructure)]
    public async Task<IActionResult> Update(Guid id, [FromBody] ProgrammeRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new UpdateProgrammeCommand(id, request), ct).ConfigureAwait(false));
    }

    [HttpDelete("{id:guid}")]
    [RequirePermission(AcademicRegistryAccess.ManageStructure)]
    public async Task<IActionResult> Archive(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new ArchiveProgrammeCommand(id), ct).ConfigureAwait(false));
    }
}
