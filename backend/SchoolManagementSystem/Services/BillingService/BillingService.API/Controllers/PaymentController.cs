using BillingService.Application.DTOs;
using BillingService.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolManagementSystem.Messaging;

namespace BillingService.API.Controllers;

[ApiController]
[Authorize]
[Route("api/billing/payments")]
public sealed class PaymentController(
    PaymentService service,
    IRabbitMqEventPublisher eventPublisher) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PaymentResponse>>> GetAll(
        [FromQuery] Guid? invoiceId,
        CancellationToken ct)
        => Ok(await service.GetAllAsync(invoiceId, ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<PaymentResponse>> GetById(
        Guid id,
        CancellationToken ct)
        => Ok(await service.GetByIdAsync(id, ct));

    [HttpPost]
    public async Task<ActionResult<PaymentResponse>> Create(
        CreatePaymentRequest request,
        CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);

        await eventPublisher.PublishAsync("payment.created", new
        {
            paymentId = result.Id,
            invoiceId = result.InvoiceId,
            amount = result.Amount,
            status = result.Status.ToString(),
            externalTransactionId = result.ExternalTransactionId
        }, ct);

        return Ok(result);
    }
}
