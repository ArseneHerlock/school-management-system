using BillingService.Application.DTOs;using BillingService.Application.Services;using Microsoft.AspNetCore.Mvc;
namespace BillingService.API.Controllers;
[ApiController][Route("api/billing/refunds")]
public sealed class RefundController(RefundService service):ControllerBase
{
 [HttpPost]public async Task<ActionResult<RefundResponse>>Create(CreateRefundRequest request,CancellationToken ct)=>Ok(await service.CreateAsync(request,ct));
}
