using BillingService.Application.DTOs;using BillingService.Application.Services;using Microsoft.AspNetCore.Mvc;using Microsoft.AspNetCore.Authorization;
namespace BillingService.API.Controllers;
[ApiController][Authorize][Route("api/billing/fees")]
public sealed class FeeController(FeeService service):ControllerBase
{
 [HttpGet]public async Task<ActionResult<IReadOnlyList<FeeResponse>>>Get([FromQuery]string schoolYear,CancellationToken ct)=>Ok(await service.GetActiveAsync(schoolYear,ct));
 [Authorize(Roles="ADMIN")]
 [HttpPost]public async Task<ActionResult<FeeResponse>>Create(CreateFeeRequest request,CancellationToken ct)=>Ok(await service.CreateAsync(request,ct));
}
