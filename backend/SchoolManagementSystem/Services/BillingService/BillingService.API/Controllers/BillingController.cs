using BillingService.Application.DTOs;
using BillingService.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolManagementSystem.Messaging;

namespace BillingService.API.Controllers;

[ApiController]
[Authorize]
[Route("api/billing")]
public sealed class BillingController(
    BillingManager service,
    IRabbitMqEventPublisher eventPublisher) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<BillingResponse>>> GetAll(
        [FromQuery] Guid? childId,
        [FromQuery] Guid? payerId,
        [FromQuery] string? schoolYear,
        CancellationToken cancellationToken)
        => Ok(await service.GetAllAsync(childId, payerId, schoolYear, cancellationToken));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<BillingResponse>> GetById(
        Guid id,
        CancellationToken cancellationToken)
        => Ok(await service.GetByIdAsync(id, cancellationToken));

    [HttpPost]
    public async Task<ActionResult<BillingResponse>> Create(
        CreateBillingRequest request,
        CancellationToken cancellationToken)
    {
        var result = await service.CreateAsync(request, cancellationToken);

        await eventPublisher.PublishAsync("billing.created", new
        {
            billingId = result.Id,
            childId = result.ChildId,
            payerId = result.PayerId,
            billingPeriod = result.BillingPeriod,
            schoolYear = result.SchoolYear,
            status = result.Status
        }, cancellationToken);

        return Ok(result);
    }

    [HttpPut("{id:guid}/cancel")]
    public async Task<ActionResult<BillingResponse>> Cancel(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await service.CancelAsync(id, cancellationToken);

        await eventPublisher.PublishAsync("billing.cancelled", new
        {
            billingId = result.Id,
            childId = result.ChildId,
            payerId = result.PayerId,
            status = result.Status
        }, cancellationToken);

        return Ok(result);
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult<BillingResponse>> Delete(
        Guid id,
        CancellationToken cancellationToken)
    {
        var result = await service.CancelAsync(id, cancellationToken);

        await eventPublisher.PublishAsync("billing.cancelled", new
        {
            billingId = result.Id,
            childId = result.ChildId,
            payerId = result.PayerId,
            status = result.Status
        }, cancellationToken);

        return Ok(result);
    }
}