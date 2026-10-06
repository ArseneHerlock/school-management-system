using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ScheduleService.Application.DTOs;
using ScheduleService.Application.Exceptions;
using ScheduleService.Application.Interfaces;
using ScheduleService.Domain.Enums;

namespace ScheduleService.API.Controllers;

[ApiController]
[Authorize]
[Route("api/schedules")]
public class SchedulesController : ControllerBase
{
    private readonly IScheduleService _scheduleService;

    public SchedulesController(IScheduleService scheduleService)
    {
        _scheduleService = scheduleService;
    }

    /// <summary>
    /// Lấy danh sách lịch trình theo bộ lọc tổng quát
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? search,
        [FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate,
        [FromQuery] int? thang,
        [FromQuery] int? nam,
        [FromQuery] string? lopId,
        [FromQuery] LoaiSuKien? loaiSuKien,
        [FromQuery] TrangThaiDuyet? trangThai,
        [FromQuery] string? role,
        [FromQuery] string? userId,
        CancellationToken cancellationToken)
    {
        var filter = new ScheduleFilterDto
        {
            Search = search,
            FromDate = fromDate,
            ToDate = toDate,
            Thang = thang,
            Nam = nam,
            LopId = lopId,
            LoaiSuKien = loaiSuKien,
            TrangThai = trangThai,
            Role = role,
            UserId = userId
        };

        var result = await _scheduleService.GetAllAsync(filter, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Lấy toàn bộ lịch dành riêng cho Quản trị viên (Admin)
    /// </summary>
    [HttpGet("admin")]
    public async Task<IActionResult> GetForAdmin(
        [FromQuery] string? search,
        [FromQuery] int? thang,
        [FromQuery] int? nam,
        [FromQuery] string? lopId,
        [FromQuery] TrangThaiDuyet? trangThai,
        CancellationToken cancellationToken)
    {
        var filter = new ScheduleFilterDto
        {
            Search = search,
            Thang = thang,
            Nam = nam,
            LopId = lopId,
            TrangThai = trangThai
        };

        var result = await _scheduleService.GetForAdminAsync(filter, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Lấy lịch trình dành cho Giáo viên (sự kiện đã duyệt, lịch họp, công tác, sự kiện do chính giáo viên tạo)
    /// </summary>
    [HttpGet("teacher")]
    public async Task<IActionResult> GetForTeacher(
        [FromQuery] string teacherId,
        [FromQuery] string? lopId,
        [FromQuery] int? thang,
        [FromQuery] int? nam,
        [FromQuery] string? search,
        CancellationToken cancellationToken)
    {
        var filter = new ScheduleFilterDto
        {
            Search = search,
            Thang = thang,
            Nam = nam,
            LopId = lopId
        };

        var result = await _scheduleService.GetForTeacherAsync(teacherId, lopId, filter, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Lấy lịch trình dành cho Phụ huynh (CHỈ ĐƯỢC XEM TIẾT HỌC VÀ SỰ KIỆN Ở TRƯỜNG ĐÃ ĐƯỢC DUYỆT)
    /// </summary>
    [HttpGet("parent")]
    public async Task<IActionResult> GetForParent(
        [FromQuery] string? lopId,
        [FromQuery] int? thang,
        [FromQuery] int? nam,
        [FromQuery] string? search,
        CancellationToken cancellationToken)
    {
        var filter = new ScheduleFilterDto
        {
            Search = search,
            Thang = thang,
            Nam = nam,
            LopId = lopId
        };

        var result = await _scheduleService.GetForParentAsync(lopId, filter, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Lấy danh sách các sự kiện đang chờ Admin phê duyệt
    /// </summary>
    [HttpGet("pending")]
    public async Task<IActionResult> GetPendingApproval(CancellationToken cancellationToken)
    {
        var result = await _scheduleService.GetPendingApprovalAsync(cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Xem chi tiết một sự kiện/tiết học theo ID
    /// </summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(
        string id,
        [FromQuery] string? role,
        [FromQuery] string? lopId,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await _scheduleService.GetByIdAsync(id, role, lopId, cancellationToken);
            return Ok(result);
        }
        catch (NotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Thêm sự kiện mới (Admin tạo tự động duyệt, Giáo viên tạo sẽ ở trạng thái Pending chờ duyệt)
    /// </summary>
    [Authorize(Roles = "ADMIN,GIAO_VIEN")]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateScheduleDto dto, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _scheduleService.CreateAsync(dto, cancellationToken);
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }
        catch (ValidationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Cập nhật thông tin sự kiện
    /// </summary>
    [Authorize(Roles = "ADMIN,GIAO_VIEN")]
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, [FromBody] UpdateScheduleDto dto, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _scheduleService.UpdateAsync(id, dto, cancellationToken);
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
    /// Xóa sự kiện (Admin có thể xóa mọi sự kiện, Giáo viên chỉ xóa được sự kiện do mình tạo)
    /// </summary>
    [Authorize(Roles = "ADMIN,GIAO_VIEN")]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(
        string id,
        [FromQuery] string userId,
        [FromQuery] string userRole,
        CancellationToken cancellationToken)
    {
        try
        {
            await _scheduleService.DeleteAsync(id, userId, userRole, cancellationToken);
            return Ok(new { message = "Đã xóa sự kiện thành công." });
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
    /// Admin phê duyệt sự kiện
    /// </summary>
    [Authorize(Roles = "ADMIN")]
    [HttpPut("{id}/approve")]
    public async Task<IActionResult> Approve(string id, [FromBody] ApproveScheduleDto dto, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _scheduleService.ApproveAsync(id, dto, cancellationToken);
            return Ok(result);
        }
        catch (NotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Admin từ chối phê duyệt sự kiện kèm lý do
    /// </summary>
    [Authorize(Roles = "ADMIN")]
    [HttpPut("{id}/reject")]
    public async Task<IActionResult> Reject(string id, [FromBody] RejectScheduleDto dto, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _scheduleService.RejectAsync(id, dto, cancellationToken);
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
    /// Thống kê sự kiện theo tháng (Hoạt động, Họp, Kiểm tra, Lễ/nghỉ, Nhắc nhở...)
    /// </summary>
    [HttpGet("statistics")]
    public async Task<IActionResult> GetMonthlyStatistics(
        [FromQuery] int thang,
        [FromQuery] int nam,
        [FromQuery] string? lopId,
        CancellationToken cancellationToken)
    {
        var result = await _scheduleService.GetMonthlyStatisticsAsync(thang, nam, lopId, cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Lấy danh sách sự kiện sắp tới trong N ngày (mặc định 7 ngày)
    /// </summary>
    [HttpGet("upcoming")]
    public async Task<IActionResult> GetUpcoming(
        [FromQuery] int days = 7,
        [FromQuery] string? role = null,
        [FromQuery] string? lopId = null,
        CancellationToken cancellationToken = default)
    {
        var result = await _scheduleService.GetUpcomingAsync(days, role, lopId, cancellationToken);
        return Ok(result);
    }
}
