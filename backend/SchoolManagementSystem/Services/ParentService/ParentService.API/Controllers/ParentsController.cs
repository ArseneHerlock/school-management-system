using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParentService.Application.DTOs;
using ParentService.Application.Exceptions;
using ParentService.Application.Interfaces;
using SchoolManagementSystem.Messaging;

namespace ParentService.API.Controllers;

[ApiController]
[Authorize]
[Route("api/parents")]
public class ParentsController : ControllerBase
{
    private readonly IParentService _parentService;
    private readonly IRabbitMqEventPublisher _events;

    public ParentsController(IParentService parentService, IRabbitMqEventPublisher events)
    {
        _parentService = parentService;
        _events = events;
    }

    /// <summary>
    /// Tra cứu danh sách phụ huynh
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? search, CancellationToken cancellationToken)
    {
        var result = await _parentService.GetAllAsync(search, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Tra cứu thông tin chi tiết phụ huynh theo ID tài khoản hiện tại
    /// </summary>
    [HttpGet("me")]
    [Authorize(Roles = "PHU_HUYNH")]
    public async Task<IActionResult> GetCurrentParent(CancellationToken cancellationToken)
    {
        var accountId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrWhiteSpace(accountId)) return Unauthorized();

        var result = await _parentService.GetByTaiKhoanIdAsync(accountId, cancellationToken);
        return result is null ? NotFound(new { message = "Không tìm thấy hồ sơ phụ huynh cho tài khoản hiện tại." }) : Ok(result);
    }

    /// <summary>
    /// Cập nhật thông tin phụ huynh cho tài khoản hiện tại
    /// </summary>
    [HttpPut("me")]
    [Authorize(Roles = "PHU_HUYNH")]
    public async Task<IActionResult> UpdateCurrentParent([FromBody] UpdateParentDto dto, CancellationToken cancellationToken)
    {
        var accountId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        if (string.IsNullOrWhiteSpace(accountId)) return Unauthorized();

        var existing = await _parentService.GetByTaiKhoanIdAsync(accountId, cancellationToken);
        if (existing is null) return NotFound(new { message = "Không tìm thấy hồ sơ phụ huynh cho tài khoản hiện tại." });

        try
        {
            var result = await _parentService.UpdateAsync(existing.Id, dto, cancellationToken);
            _events.Publish("parent.updated", new { result.Id, result.HoTen, result.SoDienThoai, result.TaiKhoanId, OccurredAt = DateTime.UtcNow });
            return Ok(result);
        }
        catch (ValidationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(string id, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _parentService.GetByIdAsync(id, cancellationToken);
            return Ok(result);
        }
        catch (NotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Thêm thông tin phụ huynh mới
    /// </summary>
    [Authorize(Roles = "ADMIN")]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateParentDto dto, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _parentService.CreateAsync(dto, cancellationToken);
            _events.Publish("parent.created", new { result.Id, result.HoTen, result.SoDienThoai, result.TaiKhoanId, OccurredAt = DateTime.UtcNow });
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }
        catch (ValidationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Cập nhật thông tin phụ huynh theo ID
    /// </summary>
    [Authorize(Roles = "ADMIN,PHU_HUYNH")]
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, [FromBody] UpdateParentDto dto, CancellationToken cancellationToken)
    {
        if (User.IsInRole("PHU_HUYNH") && !User.IsInRole("ADMIN"))
        {
            var accountId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
            var current = await _parentService.GetByTaiKhoanIdAsync(accountId ?? "", cancellationToken);
            if (current == null || current.Id != id)
            {
                return Forbid();
            }
        }
        try
        {
            var result = await _parentService.UpdateAsync(id, dto, cancellationToken);
            _events.Publish("parent.updated", new { result.Id, result.HoTen, result.SoDienThoai, result.TaiKhoanId, OccurredAt = DateTime.UtcNow });
            return Ok(result);
        }
        catch (NotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (ValidationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Xóa phụ huynh theo ID
    /// </summary>
    [Authorize(Roles = "ADMIN")]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id, CancellationToken cancellationToken)
    {
        try
        {
            await _parentService.DeleteAsync(id, cancellationToken);
            _events.Publish("parent.deleted", new { Id = id, OccurredAt = DateTime.UtcNow });
            return NoContent();
        }
        catch (NotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }
}
