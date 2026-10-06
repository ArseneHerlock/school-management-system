using BillingService.Application.DTOs;using BillingService.Application.Services;using Microsoft.AspNetCore.Mvc;using Microsoft.AspNetCore.Authorization;
namespace BillingService.API.Controllers;
[ApiController][Authorize][Route("api/billing/payments")]
public sealed class PaymentController(PaymentService service):ControllerBase
{
 [HttpGet]
 public async Task<ActionResult<IReadOnlyList<PaymentResponse>>>GetAll([FromQuery]Guid? invoiceId,CancellationToken ct)=>Ok(await service.GetAllAsync(invoiceId,ct));
 [HttpPost]public async Task<ActionResult<PaymentResponse>>Create(CreatePaymentRequest request,CancellationToken ct)=>Ok(await service.CreateAsync(request,ct));
}
