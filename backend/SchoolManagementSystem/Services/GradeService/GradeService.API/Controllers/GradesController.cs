using Microsoft.AspNetCore.Authorization;
using GradeService.Application.DTOs;
using GradeService.Application.Exceptions;
using GradeService.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;
using SchoolManagementSystem.Messaging;

namespace GradeService.API.Controllers;

[ApiController]
[Authorize]
[Route("api/grades")]
public class GradesController : ControllerBase
{
    private readonly IGradeService _gradeService;
    private readonly IRabbitMqEventPublisher _eventPublisher;

    public GradesController(IGradeService gradeService, IRabbitMqEventPublisher eventPublisher)
    {
        _gradeService = gradeService;
        _eventPublisher = eventPublisher;
    }

    /// <summary>
    /// Tra cứu danh sách tất cả các khối học
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? search, CancellationToken cancellationToken)
    {
        var result = await _gradeService.GetAllAsync(search, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Tra cứu chi tiết khối học theo ID hoặc Mã Khối
    /// </summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(string id, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return BadRequest(new { message = "ID hoặc Mã khối không hợp lệ." });
        }

        try
        {
            var result = await _gradeService.GetByIdAsync(id, cancellationToken);
            return Ok(result);
        }
        catch (NotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Tạo mới một khối học
    /// </summary>
    [Authorize(Roles = "ADMIN")]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateGradeDto dto, CancellationToken cancellationToken)
    {
        if (dto == null)
        {
            return BadRequest(new { message = "Dữ liệu không được để trống." });
        }

        try
        {
            var result = await _gradeService.CreateAsync(dto, cancellationToken);

            await _eventPublisher.PublishAsync("grade.created", new
            {
                gradeId = result.Id,
                code = result.MaKhoi,
                name = result.TenKhoi,
                startAge = result.DoTuoiBatDau,
                endAge = result.DoTuoiKetThuc
            }, cancellationToken);

            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }
        catch (ValidationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Cập nhật thông tin khối học
    /// </summary>
    [Authorize(Roles = "ADMIN")]
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, [FromBody] UpdateGradeDto dto, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return BadRequest(new { message = "ID hoặc Mã khối không hợp lệ." });
        }

        if (dto == null)
        {
            return BadRequest(new { message = "Dữ liệu cập nhật không được để trống." });
        }

        try
        {
            var result = await _gradeService.UpdateAsync(id, dto, cancellationToken);

            await _eventPublisher.PublishAsync("grade.updated", new
            {
                gradeId = result.Id,
                code = result.MaKhoi,
                name = result.TenKhoi,
                startAge = result.DoTuoiBatDau,
                endAge = result.DoTuoiKetThuc
            }, cancellationToken);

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
    /// Xóa một khối học
    /// </summary>
    [Authorize(Roles = "ADMIN")]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(id))
        {
            return BadRequest(new { message = "ID hoặc Mã khối không hợp lệ." });
        }

        try
        {
            await _gradeService.DeleteAsync(id, cancellationToken);

            await _eventPublisher.PublishAsync("grade.deleted", new
            {
                gradeId = id
            }, cancellationToken);

            return NoContent();
        }
        catch (NotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }
}