using BillingService.Application.DTOs;
using BillingService.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolManagementSystem.Messaging;

namespace BillingService.API.Controllers;

[ApiController]
[Authorize]
[Route("api/billing/invoices")]
public sealed class InvoiceController(
    InvoiceService service,
    IRabbitMqEventPublisher eventPublisher) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<InvoiceResponse>>> GetAll(
        [FromQuery] Guid? childId,
        [FromQuery] Guid? payerId,
        [FromQuery] string? status,
        CancellationToken ct)
        => Ok(await service.GetAllAsync(childId, payerId, status, ct));

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<InvoiceResponse>> Get(
        Guid id,
        CancellationToken ct)
        => Ok(await service.GetAsync(id, ct));

    [HttpPost]
    public async Task<ActionResult<InvoiceResponse>> Create(
        CreateInvoiceRequest request,
        CancellationToken ct)
    {
        var result = await service.CreateAsync(request, ct);

        await eventPublisher.PublishAsync("invoice.created", new
        {
            invoiceId = result.Id,
            invoiceNumber = result.InvoiceNumber,
            childId = result.ChildId,
            payerId = result.PayerId,
            totalAmount = result.TotalAmount,
            status = result.Status
        }, ct);

        return Ok(result);
    }

    [HttpPut("{id:guid}/cancel")]
    public async Task<ActionResult<InvoiceResponse>> CancelInvoice(
        Guid id,
        CancellationToken ct)
    {
        var result = await service.CancelAsync(id, ct);

        await eventPublisher.PublishAsync("invoice.cancelled", new
        {
            invoiceId = result.Id,
            invoiceNumber = result.InvoiceNumber,
            childId = result.ChildId,
            payerId = result.PayerId,
            status = result.Status
        }, ct);

        return Ok(result);
    }

    [HttpDelete("{id:guid}")]
    public async Task<ActionResult<InvoiceResponse>> Delete(
        Guid id,
        CancellationToken ct)
    {
        var result = await service.CancelAsync(id, ct);

        await eventPublisher.PublishAsync("invoice.cancelled", new
        {
            invoiceId = result.Id,
            invoiceNumber = result.InvoiceNumber,
            childId = result.ChildId,
            payerId = result.PayerId,
            status = result.Status
        }, ct);

        return Ok(result);
    }

    [HttpPut("{id:guid}/discount")]
    public async Task<ActionResult<InvoiceResponse>> ApplyDiscount(
        Guid id,
        [FromBody] decimal discountAmount,
        CancellationToken ct)
    {
        var result = await service.ApplyDiscountAsync(id, discountAmount, ct);
        return Ok(result);
    }
}
