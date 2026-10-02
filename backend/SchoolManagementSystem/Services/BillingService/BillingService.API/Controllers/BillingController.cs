using BillingService.Application.DTOs;
using BillingService.Application.Services;
using Microsoft.AspNetCore.Mvc;

namespace BillingService.API.Controllers;

[ApiController]
[Route("api/billing")]
public sealed class BillingController(
    BillingManager service) : ControllerBase
{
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