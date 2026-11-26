using Asp.Versioning;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using LE.Api.Common.Authorization;
using LE.Api.Common.Controllers;
using LE.Application.Features.ControlPlane.Kyc.Commands;
using LE.Application.Features.ControlPlane.Kyc.Contracts;
using LE.SharedKernel.Dtos.Common;
using LE.SharedKernel.Features.ControlPlane;
using LE.SharedKernel.Features.ControlPlane.Kyc.Dtos;

namespace LE.Api.Features.ControlPlane.Kyc.Controllers;

[ApiController]
[ApiVersion("1.0")]
[Authorize]
[Route("api/v{version:apiVersion}/control-plane/kyc/retention")]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public sealed class KycRetentionController(IKycRetentionService retention, ISender sender) : BaseController
{
    [HttpGet("policies")]
    [RequirePermission(PlatformPermissions.ViewKyc)]
    public async Task<IActionResult> Policies(CancellationToken cancellationToken)
    {
        return HandleResponse(await retention.PoliciesAsync(cancellationToken).ConfigureAwait(false));
    }

    [HttpPost("policies")]
    [RequirePermission(PlatformPermissions.ManageKycRetention)]
    public async Task<IActionResult> Publish(PublishKycRetentionPolicyRequest request, CancellationToken cancellationToken)
    {
        return HandleResponse(await sender.Send(new PublishKycRetentionPolicyCommand(request), cancellationToken).ConfigureAwait(false));
    }

    [HttpGet("cases/{tenantId:guid}")]
    [RequirePermission(PlatformPermissions.ViewKyc)]
    public async Task<IActionResult> Status(Guid tenantId, CancellationToken cancellationToken)
    {
        return HandleResponse(await retention.StatusAsync(tenantId, cancellationToken).ConfigureAwait(false));
    }

    [HttpPost("cases/{tenantId:guid}")]
    [RequirePermission(PlatformPermissions.ManageKycRetention)]
    public async Task<IActionResult> Change(Guid tenantId, KycRetentionActionRequest request, CancellationToken cancellationToken)
    {
        if (request.Action is "hold" or "release") return HandleResponse(AppResponses.Failure<bool>("Use the legal-hold operation."));
        return HandleResponse(await sender.Send(new ActOnKycRetentionCommand(tenantId, request), cancellationToken).ConfigureAwait(false));
    }

    [HttpPost("cases/{tenantId:guid}/hold")]
    [RequirePermission(PlatformPermissions.ManageKycHolds)]
    public async Task<IActionResult> Hold(Guid tenantId, KycRetentionActionRequest request, CancellationToken cancellationToken)
    {
        if (request.Action is not ("hold" or "release")) return HandleResponse(AppResponses.Failure<bool>("Choose a legal-hold operation."));
        return HandleResponse(await sender.Send(new ActOnKycRetentionCommand(tenantId, request), cancellationToken).ConfigureAwait(false));
    }
}
