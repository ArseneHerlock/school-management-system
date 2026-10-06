using BillingService.Application.DTOs;
using BillingService.Application.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;

namespace BillingService.API.Controllers;

[ApiController]
[Authorize]
[Route("api/billing")]
public sealed class BillingController(
    BillingManager service) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<BillingResponse>>> GetAll([FromQuery] Guid? childId, [FromQuery] Guid? payerId, [FromQuery] string? schoolYear, CancellationToken cancellationToken)
        => Ok(await service.GetAllAsync(childId, payerId, schoolYear, cancellationToken));

    [HttpPost]
    public async Task<ActionResult<BillingResponse>> Create(
        CreateBillingRequest request,
        CancellationToken cancellationToken)
    {
        return Ok(
            await service.CreateAsync(
                request,
                cancellationToken));
    }
}