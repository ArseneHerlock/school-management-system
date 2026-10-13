using BillingService.Application.DTOs;
using BillingService.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolManagementSystem.Messaging;

namespace BillingService.API.Controllers;

[ApiController]
[Authorize]
[Route("api/billing/refunds")]
public sealed class RefundController(
    RefundService service,
    IRabbitMqEventPublisher eventPublisher) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<RefundResponse>>> GetAll(
        [FromQuery] Guid? paymentId,
        CancellationToken ct)
        => Ok(await service.GetAllAsync(paymentId, ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<RefundResponse>> GetById(
        Guid id,
        CancellationToken ct)
        => Ok(await service.GetByIdAsync(id, ct));

    [HttpPost]
    public async Task<ActionResult<RefundResponse>> Create(
        CreateRefundRequest request,
        CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);

        await eventPublisher.PublishAsync("refund.created", new
        {
            refundId = result.Id,
            paymentId = result.PaymentId,
            amount = result.Amount,
            status = result.Status
        }, ct);

        return Ok(result);
    }
}
