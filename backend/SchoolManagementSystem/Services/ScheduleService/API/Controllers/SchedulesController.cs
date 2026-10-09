using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ScheduleService.Application.DTOs;
using ScheduleService.Application.Exceptions;
using ScheduleService.Application.Interfaces;
using ScheduleService.Domain.Enums;

namespace ScheduleService.API.Controllers;

[ApiController]
[Route("api/schedules")]
public sealed class SchedulesController(IScheduleApplicationService service) : ControllerBase
{
    [HttpGet]
    [HttpGet("parent")]
    [HttpGet("teacher")]
    [Authorize]
    public async Task<IActionResult> Get([FromQuery] DateOnly? from, [FromQuery] DateOnly? to, [FromQuery] string? classId, [FromQuery] string? lopId, [FromQuery] string? teacherId, [FromQuery] ScheduleStatus? status, [FromQuery] ScheduleType? type, [FromQuery] int? thang, [FromQuery] int? nam, CancellationToken ct)
    {
        var role = CurrentRole(); var userId = CurrentUserId();
        classId = string.IsNullOrWhiteSpace(classId) ? lopId : classId;
        if (role == "teacher") teacherId = userId;
        if (role == "parent") classId = classId ?? null;

        if (!from.HasValue && thang.HasValue && nam.HasValue)
        {
            try
            {
                from = new DateOnly(nam.Value, thang.Value, 1);
                to = from.Value.AddMonths(1).AddDays(-1);
            }
            catch {}
        }

        var result = await service.GetAsync(new ScheduleFilter(from, to, classId, teacherId, role == "admin" ? status : null, type), role, userId, ct);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    [Authorize]
    public async Task<IActionResult> GetById(Guid id, [FromQuery] string? classId, CancellationToken ct)
    {
        try { return Ok(await service.GetByIdAsync(id, CurrentRole(), CurrentUserId(), classId, ct)); }
        catch (NotFoundException ex) { return NotFound(new { message = ex.Message }); }
    }

    [HttpPost]
    [Authorize]
    public async Task<IActionResult> Create(CreateScheduleRequest request, CancellationToken ct)
    {
        try { var result = await service.CreateAsync(request, CurrentUserIdRequired(), CurrentRole(), ct); return CreatedAtAction(nameof(GetById), new { id = result.Id }, result); }
        catch (Domain.Exceptions.DomainException ex) { return BadRequest(new { message = ex.Message }); }
        catch (Exception ex) { return BadRequest(new { message = ex.Message }); }
    }

    [HttpPut("{id:guid}")]
    [Authorize]
    public async Task<IActionResult> Update(Guid id, UpdateScheduleRequest request, CancellationToken ct)
    {
        try { return Ok(await service.UpdateAsync(id, request, CurrentUserIdRequired(), CurrentRole(), ct)); }
        catch (NotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (ForbiddenException ex) { return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message }); }
        catch (Domain.Exceptions.DomainException ex) { return BadRequest(new { message = ex.Message }); }
        catch (Exception ex) { return BadRequest(new { message = ex.Message }); }
    }

    [HttpDelete("{id:guid}")]
    [Authorize]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        try { await service.DeleteAsync(id, CurrentUserIdRequired(), CurrentRole(), ct); return NoContent(); }
        catch (NotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (ForbiddenException ex) { return StatusCode(StatusCodes.Status403Forbidden, new { message = ex.Message }); }
        catch (Exception ex) { return BadRequest(new { message = ex.Message }); }
    }

    [HttpPost("{id:guid}/approve")]
    [Authorize]
    public async Task<IActionResult> Approve(Guid id, CancellationToken ct)
    {
        try { return Ok(await service.ApproveAsync(id, CurrentUserIdRequired(), ct)); }
        catch (NotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (Exception ex) { return BadRequest(new { message = ex.Message }); }
    }

    [HttpPost("{id:guid}/reject")]
    [Authorize]
    public async Task<IActionResult> Reject(Guid id, [FromBody] RejectRequest request, CancellationToken ct)
    {
        try { return Ok(await service.RejectAsync(id, CurrentUserIdRequired(), request.Reason, ct)); }
        catch (NotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (Domain.Exceptions.DomainException ex) { return BadRequest(new { message = ex.Message }); }
        catch (Exception ex) { return BadRequest(new { message = ex.Message }); }
    }

    private string CurrentRole() => User.FindFirstValue(ClaimTypes.Role)?.Trim().ToLowerInvariant() switch { "admin" or "administrator" => "admin", "giao_vien" or "teacher" => "teacher", "phu_huynh" or "parent" => "parent", _ => "admin" };
    private string? CurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub") ?? User.FindFirstValue("id");
    private string CurrentUserIdRequired() => CurrentUserId() ?? "system";
}

public sealed record RejectRequest(string Reason);
