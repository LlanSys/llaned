using Asp.Versioning;
using LE.Api.Common.Authorization;
using LE.Api.Common.Controllers;
using LE.Application.Features.AcademicRegistry.Faculties;
using LE.SharedKernel.Features.AcademicRegistry;
using LE.SharedKernel.Features.AcademicRegistry.Structure.Dtos;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LE.Api.Features.AcademicRegistry.Structure.Controllers;

[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/academic-registry/faculties")]
[ApiController]
[Authorize]
[RequireModule(AcademicRegistryAccess.ModuleKey, AcademicRegistryAccess.StructurePage)]
public sealed class FacultiesController(ISender sender) : BaseController
{
    [HttpGet]
    [RequirePermission(AcademicRegistryAccess.ViewStructure)]
    public async Task<IActionResult> List(CancellationToken ct, [FromQuery] int page = 1, [FromQuery] int pageSize = 25,
        [FromQuery] string? search = null)
    {
        return HandleResponse(await sender.Send(new GetFacultiesQuery(page, pageSize, search), ct).ConfigureAwait(false));
    }

    [HttpPost]
    [RequirePermission(AcademicRegistryAccess.ManageStructure)]
    public async Task<IActionResult> Create([FromBody] FacultyRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new CreateFacultyCommand(request), ct).ConfigureAwait(false));
    }

    [HttpPut("{id:guid}")]
    [RequirePermission(AcademicRegistryAccess.ManageStructure)]
    public async Task<IActionResult> Update(Guid id, [FromBody] FacultyRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new UpdateFacultyCommand(id, request), ct).ConfigureAwait(false));
    }

    [HttpDelete("{id:guid}")]
    [RequirePermission(AcademicRegistryAccess.ManageStructure)]
    public async Task<IActionResult> Archive(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new ArchiveFacultyCommand(id), ct).ConfigureAwait(false));
    }
}
