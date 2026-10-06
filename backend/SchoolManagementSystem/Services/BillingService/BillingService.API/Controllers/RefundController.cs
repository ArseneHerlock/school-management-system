using BillingService.Application.DTOs;using BillingService.Application.Services;using Microsoft.AspNetCore.Mvc;using Microsoft.AspNetCore.Authorization;
namespace BillingService.API.Controllers;
[ApiController][Authorize][Route("api/billing/refunds")]
public sealed class RefundController(RefundService service):ControllerBase
{
 [HttpGet]
 public async Task<ActionResult<IReadOnlyList<RefundResponse>>>GetAll([FromQuery]Guid? paymentId,CancellationToken ct)=>Ok(await service.GetAllAsync(paymentId,ct));
 [HttpPost]public async Task<ActionResult<RefundResponse>>Create(CreateRefundRequest request,CancellationToken ct)=>Ok(await service.CreateAsync(request,ct));
}
