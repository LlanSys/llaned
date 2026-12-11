using Asp.Versioning;
using LE.Api.Common.Authorization;
using LE.Api.Common.Controllers;
using LE.Application.Features.AcademicRegistry.Offerings;
using LE.SharedKernel.Features.AcademicRegistry;
using LE.SharedKernel.Features.AcademicRegistry.Offerings.Dtos;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LE.Api.Features.AcademicRegistry.Offerings.Controllers;

[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/academic-registry/offerings")]
[ApiController]
[Authorize]
[RequireModule(AcademicRegistryAccess.ModuleKey, AcademicRegistryAccess.OfferingsPage)]
public sealed class OfferingsController(ISender sender) : BaseController
{
    [HttpGet]
    [RequirePermission(AcademicRegistryAccess.ViewOfferings)]
    public async Task<IActionResult> List(CancellationToken ct, [FromQuery] int page = 1, [FromQuery] int pageSize = 25,
        [FromQuery] string? search = null, [FromQuery] Guid? parentId = null)
    {
        return HandleResponse(await sender.Send(new GetOfferingsQuery(page, pageSize, search, parentId), ct).ConfigureAwait(false));
    }

    [HttpGet("{id:guid}")]
    [RequirePermission(AcademicRegistryAccess.ViewOfferings)]
    public async Task<IActionResult> Get(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new GetOfferingQuery(id), ct).ConfigureAwait(false));
    }

    [HttpPost]
    [RequirePermission(AcademicRegistryAccess.ManageOfferings)]
    public async Task<IActionResult> Create([FromBody] CreateOfferingRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new CreateOfferingCommand(request), ct).ConfigureAwait(false));
    }

    [HttpPost("{id:guid}/lecturers")]
    [RequirePermission(AcademicRegistryAccess.ManageOfferings)]
    public async Task<IActionResult> AssignLecturer(Guid id, [FromBody] AssignLecturerRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new AssignLecturerCommand(id, request), ct).ConfigureAwait(false));
    }

    [HttpPost("{id:guid}/lecturers/invite")]
    [RequirePermission(AcademicRegistryAccess.ManageOfferings)]
    public async Task<IActionResult> InviteLecturer(Guid id, [FromBody] InviteLecturerRequest request, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new InviteLecturerCommand(id, request), ct).ConfigureAwait(false));
    }

    [HttpPost("{id:guid}/lecturers/{userId}/invitation")]
    [RequirePermission(AcademicRegistryAccess.ManageOfferings)]
    public async Task<IActionResult> ResendLecturerInvitation(Guid id, string userId, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new ResendLecturerInvitationCommand(id, userId), ct).ConfigureAwait(false));
    }

    [HttpDelete("{id:guid}/lecturers/{userId}")]
    [RequirePermission(AcademicRegistryAccess.ManageOfferings)]
    public async Task<IActionResult> UnassignLecturer(Guid id, string userId, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new UnassignLecturerCommand(id, userId), ct).ConfigureAwait(false));
    }

    [HttpPost("{id:guid}/activate")]
    [RequirePermission(AcademicRegistryAccess.ManageOfferings)]
    public async Task<IActionResult> Activate(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new ChangeOfferingStatusCommand(id, true), ct).ConfigureAwait(false));
    }

    [HttpPost("{id:guid}/close")]
    [RequirePermission(AcademicRegistryAccess.ManageOfferings)]
    public async Task<IActionResult> Close(Guid id, CancellationToken ct)
    {
        return HandleResponse(await sender.Send(new ChangeOfferingStatusCommand(id, false), ct).ConfigureAwait(false));
    }
}
