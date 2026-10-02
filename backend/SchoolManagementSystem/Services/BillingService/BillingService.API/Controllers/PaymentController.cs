using BillingService.Application.DTOs;using BillingService.Application.Services;using Microsoft.AspNetCore.Mvc;
namespace BillingService.API.Controllers;
[ApiController][Route("api/billing/payments")]
public sealed class PaymentController(PaymentService service):ControllerBase
{
 [HttpPost]public async Task<ActionResult<PaymentResponse>>Create(CreatePaymentRequest request,CancellationToken ct)=>Ok(await service.CreateAsync(request,ct));
}
