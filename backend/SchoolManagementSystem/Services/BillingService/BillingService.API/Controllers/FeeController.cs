using BillingService.Application.DTOs;
using BillingService.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolManagementSystem.Messaging;

namespace BillingService.API.Controllers;

[ApiController]
[Authorize]
[Route("api/billing/fees")]
public sealed class FeeController(
    FeeService service,
    IRabbitMqEventPublisher eventPublisher) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<FeeResponse>>> Get(
        [FromQuery] string? schoolYear,
        CancellationToken ct)
        => Ok(await service.GetActiveAsync(schoolYear, ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<FeeResponse>> GetById(
        Guid id,
        CancellationToken ct)
        => Ok(await service.GetByIdAsync(id, ct));

    [Authorize(Roles = "ADMIN,Admin")]
    [HttpPost]
    public async Task<ActionResult<FeeResponse>> Create(
        CreateFeeRequest request,
        CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);

        await eventPublisher.PublishAsync("fee.created", new
        {
            feeId = result.Id,
            name = result.Name,
            chargeType = result.ChargeType.ToString(),
            amount = result.Amount,
            schoolYear = result.SchoolYear
        }, ct);

        return Ok(result);
    }

    [Authorize(Roles = "ADMIN,Admin")]
    [HttpPut("{id:guid}")]
    public async Task<ActionResult<FeeResponse>> Update(
        Guid id,
        [FromBody] UpdateFeeRequest request,
        CancellationToken ct)
    {
        var result = await service.UpdateAsync(id, request, ct);

        await eventPublisher.PublishAsync("fee.updated", new
        {
            feeId = result.Id,
            name = result.Name,
            amount = result.Amount
        }, ct);

        return Ok(result);
    }

    [Authorize(Roles = "ADMIN,Admin")]
    [HttpPut("{id:guid}/amount")]
    public async Task<ActionResult<FeeResponse>> UpdateAmount(
        Guid id,
        [FromBody] UpdateFeeAmountRequest request,
        CancellationToken ct)
    {
        var result = await service.UpdateAmountAsync(id, request.Amount, ct);

        await eventPublisher.PublishAsync("fee.updated", new
        {
            feeId = result.Id,
            name = result.Name,
            amount = result.Amount
        }, ct);

        return Ok(result);
    }

    [Authorize(Roles = "ADMIN,Admin")]
    [HttpDelete("{id:guid}")]
    public async Task<ActionResult<FeeResponse>> Deactivate(
        Guid id,
        CancellationToken ct)
    {
        var result = await service.DeactivateAsync(id, ct);

        await eventPublisher.PublishAsync("fee.deactivated", new
        {
            feeId = result.Id,
            name = result.Name
        }, ct);

        return Ok(result);
    }
}
