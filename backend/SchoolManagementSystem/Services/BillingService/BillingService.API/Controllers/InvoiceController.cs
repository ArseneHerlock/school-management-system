using BillingService.Application.DTOs;using BillingService.Application.Services;using Microsoft.AspNetCore.Mvc;using Microsoft.AspNetCore.Authorization;
namespace BillingService.API.Controllers;
[ApiController][Authorize][Route("api/billing/invoices")]
public sealed class InvoiceController(InvoiceService service):ControllerBase
{
 [HttpGet]
 public async Task<ActionResult<IReadOnlyList<InvoiceResponse>>>GetAll([FromQuery]Guid? childId,[FromQuery]Guid? payerId,[FromQuery]string? status,CancellationToken ct)=>Ok(await service.GetAllAsync(childId,payerId,status,ct));
 [HttpGet("{id:guid}")]public async Task<ActionResult<InvoiceResponse>>Get(Guid id,CancellationToken ct)=>Ok(await service.GetAsync(id,ct));
 [HttpPost]public async Task<ActionResult<InvoiceResponse>>Create(CreateInvoiceRequest request,CancellationToken ct)=>Ok(await service.CreateAsync(request,ct));
}
