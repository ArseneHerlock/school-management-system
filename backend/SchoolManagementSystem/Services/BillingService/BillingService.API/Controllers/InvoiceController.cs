using BillingService.Application.DTOs;using BillingService.Application.Services;using Microsoft.AspNetCore.Mvc;
namespace BillingService.API.Controllers;
[ApiController][Route("api/billing/invoices")]
public sealed class InvoiceController(InvoiceService service):ControllerBase
{
 [HttpGet("{id:guid}")]public async Task<ActionResult<InvoiceResponse>>Get(Guid id,CancellationToken ct)=>Ok(await service.GetAsync(id,ct));
 [HttpPost]public async Task<ActionResult<InvoiceResponse>>Create(CreateInvoiceRequest request,CancellationToken ct)=>Ok(await service.CreateAsync(request,ct));
}
