using System;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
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
    [Authorize]
    public async Task<IActionResult> Get(
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        [FromQuery] string? classId,
        [FromQuery] string? lopId,
        [FromQuery] string? teacherId,
        [FromQuery] ScheduleStatus? status,
        [FromQuery] ScheduleType? type,
        [FromQuery] int? thang,
        [FromQuery] int? nam,
        CancellationToken ct)
    {
        var role = CurrentRole();
        var userId = CurrentUserId();
        classId = string.IsNullOrWhiteSpace(classId) ? lopId : classId;
        if (role == "teacher" && string.IsNullOrWhiteSpace(teacherId)) teacherId = userId;

        if (!from.HasValue && thang.HasValue && nam.HasValue)
        {
            try
            {
                from = new DateOnly(nam.Value, thang.Value, 1);
                to = from.Value.AddMonths(1).AddDays(-1);
            }
            catch { }
        }

        var result = await service.GetAsync(
            new ScheduleFilter(from, to, classId, teacherId, role == "admin" ? status : null, type),
            role,
            userId,
            ct);
        return Ok(result);
    }

    [HttpGet("admin")]
    [Authorize]
    public async Task<IActionResult> GetAdmin(
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        [FromQuery] string? classId,
        [FromQuery] string? teacherId,
        [FromQuery] ScheduleStatus? status,
        [FromQuery] ScheduleType? type,
        CancellationToken ct)
    {
        var result = await service.GetAsync(
            new ScheduleFilter(from, to, classId, teacherId, status, type),
            "admin",
            CurrentUserId(),
            ct);
        return Ok(result);
    }

    [HttpGet("parent")]
    [Authorize]
    public async Task<IActionResult> GetParent(
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        [FromQuery] string? classId,
        [FromQuery] ScheduleType? type,
        CancellationToken ct)
    {
        var result = await service.GetAsync(
            new ScheduleFilter(from, to, classId, null, ScheduleStatus.Approved, type),
            "parent",
            CurrentUserId(),
            ct);
        return Ok(result);
    }

    [HttpGet("teacher")]
    [Authorize]
    public async Task<IActionResult> GetTeacher(
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        [FromQuery] string? classId,
        [FromQuery] string? teacherId,
        [FromQuery] ScheduleType? type,
        CancellationToken ct)
    {
        var userId = CurrentUserId();
        var targetTeacherId = string.IsNullOrWhiteSpace(teacherId) ? userId : teacherId;
        var result = await service.GetAsync(
            new ScheduleFilter(from, to, classId, targetTeacherId, null, type),
            "teacher",
            userId,
            ct);
        return Ok(result);
    }

    [HttpGet("pending")]
    [Authorize]
    public async Task<IActionResult> GetPending(
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        [FromQuery] string? classId,
        [FromQuery] string? teacherId,
        [FromQuery] ScheduleType? type,
        CancellationToken ct)
    {
        var result = await service.GetAsync(
            new ScheduleFilter(from, to, classId, teacherId, ScheduleStatus.Pending, type),
            "admin",
            CurrentUserId(),
            ct);
        return Ok(result);
    }

    [HttpGet("upcoming")]
    [Authorize]
    public async Task<IActionResult> GetUpcoming(
        [FromQuery] string? classId,
        [FromQuery] int days = 7,
        CancellationToken ct = default)
    {
        var role = CurrentRole();
        var userId = CurrentUserId();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var toDate = today.AddDays(days > 0 ? days : 7);
        var filter = new ScheduleFilter(today, toDate, classId, role == "teacher" ? userId : null, ScheduleStatus.Approved, null);
        var items = await service.GetAsync(filter, role, userId, ct);
        return Ok(items);
    }

    [HttpGet("statistics")]
    [Authorize]
    public async Task<IActionResult> GetStatistics(
        [FromQuery] DateOnly? from,
        [FromQuery] DateOnly? to,
        [FromQuery] string? classId,
        CancellationToken ct = default)
    {
        var filter = new ScheduleFilter(from, to, classId, null, null, null);
        var items = await service.GetAsync(filter, "admin", null, ct);
        var stats = new
        {
            total = items.Count,
            pending = items.Count(x => x.Status == ScheduleStatus.Pending),
            approved = items.Count(x => x.Status == ScheduleStatus.Approved),
            rejected = items.Count(x => x.Status == ScheduleStatus.Rejected),
            byType = items.GroupBy(x => x.Type.ToString())
                          .ToDictionary(g => g.Key, g => g.Count())
        };
        return Ok(stats);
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
    public async Task<IActionResult> Create([FromBody] CreateScheduleRequest request, CancellationToken ct)
    {
        try
        {
            var result = await service.CreateAsync(request, CurrentUserIdRequired(), CurrentRole(), ct);
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }
        catch (Domain.Exceptions.DomainException ex) { return BadRequest(new { message = ex.Message }); }
        catch (Exception ex) { return BadRequest(new { message = ex.Message }); }
    }

    [HttpPut("{id:guid}")]
    [Authorize]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateScheduleRequest request, CancellationToken ct)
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
    public async Task<IActionResult> Reject(Guid id, [FromBody] RejectRequest? request, CancellationToken ct)
    {
        try
        {
            var reason = request?.Reason ?? "Schedule rejected by administrator";
            return Ok(await service.RejectAsync(id, CurrentUserIdRequired(), reason, ct));
        }
        catch (NotFoundException ex) { return NotFound(new { message = ex.Message }); }
        catch (Domain.Exceptions.DomainException ex) { return BadRequest(new { message = ex.Message }); }
        catch (Exception ex) { return BadRequest(new { message = ex.Message }); }
    }

    private string CurrentRole() => User.FindFirstValue(ClaimTypes.Role)?.Trim().ToLowerInvariant() switch
    {
        "admin" or "administrator" => "admin",
        "giao_vien" or "teacher" => "teacher",
        "phu_huynh" or "parent" => "parent",
        _ => "admin"
    };

    private string? CurrentUserId() => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("sub") ?? User.FindFirstValue("id");
    private string CurrentUserIdRequired() => CurrentUserId() ?? "system";
}

public sealed record RejectRequest(string? Reason = null);
