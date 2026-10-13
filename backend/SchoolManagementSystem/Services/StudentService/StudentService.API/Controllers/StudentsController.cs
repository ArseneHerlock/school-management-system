using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SchoolManagementSystem.Messaging;
using StudentService.Application.DTOs;
using StudentService.Application.Exceptions;
using StudentService.Application.Interfaces;

namespace StudentService.API.Controllers;

[ApiController]
[Authorize]
[Route("api/students")]
public class StudentsController : ControllerBase
{
    private readonly IStudentService _studentService;
    private readonly IStudentParentService _studentParentService;
    private readonly IStudentDbContext _context;
    private readonly IRabbitMqEventPublisher _events;

    public StudentsController(
        IStudentService studentService,
        IStudentParentService studentParentService,
        IStudentDbContext context,
        IRabbitMqEventPublisher events)
    {
        _studentService = studentService;
        _studentParentService = studentParentService;
        _context = context;
        _events = events;
    }

    /// <summary>
    /// Lấy toàn bộ danh sách liên kết học sinh và phụ huynh (Bulk API cho frontend)
    /// </summary>
    [HttpGet("all-links")]
    public async Task<IActionResult> GetAllLinks(CancellationToken cancellationToken)
    {
        var links = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.ToListAsync(
            Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.AsNoTracking(_context.HocSinh_PhuHuynhs),
            cancellationToken);

        var students = await Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.ToListAsync(
            Microsoft.EntityFrameworkCore.EntityFrameworkQueryableExtensions.AsNoTracking(_context.HocSinhs),
            cancellationToken);

        var studentDict = students.ToDictionary(s => s.Id);

        return Ok(links.Select(l => new {
            studentId = l.HocSinhId.ToString(),
            parentId = l.PhuHuynhId,
            quanHe = l.QuanHe,
            laLienHeChinh = l.LaLienHeChinh,
            tenHocSinh = studentDict.TryGetValue(l.HocSinhId, out var st) ? st.TenHocSinh : "",
            ngaySinh = studentDict.TryGetValue(l.HocSinhId, out st) ? st.NgaySinh.ToString("yyyy-MM-dd") : "",
            gioiTinh = studentDict.TryGetValue(l.HocSinhId, out st) ? st.GioiTinh : "",
            lopId = studentDict.TryGetValue(l.HocSinhId, out st) ? st.LopId?.ToString() : null,
            trangThaiHoc = studentDict.TryGetValue(l.HocSinhId, out st) ? st.TrangThaiHoc : ""
        }));
    }

    /// <summary>
    /// Tra cứu danh sách học sinh
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetAll([FromQuery] string? search, [FromQuery] string? lopId, [FromQuery] string? trangThai, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _studentService.GetAllAsync(search, lopId, trangThai, cancellationToken);
            return Ok(result);
        }
        catch (ValidationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Tra cứu thông tin chi tiết học sinh theo ID
    /// </summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(string id, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _studentService.GetByIdAsync(id, cancellationToken);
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

    [HttpGet("parent/{parentId}")]
    [Authorize(Roles = "PHU_HUYNH,ADMIN")]
    public async Task<IActionResult> GetChildrenByParent(string parentId, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _studentParentService.GetStudentsByParentIdAsync(parentId, cancellationToken);
            return Ok(result);
        }
        catch (NotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Tạo mới hồ sơ học sinh
    /// </summary>
    [Authorize(Roles = "ADMIN")]
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateStudentDto dto, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _studentService.CreateAsync(dto, cancellationToken);
            _events.Publish("student.created", new { result.Id, result.TenHocSinh, result.LopId, result.TrangThaiHoc, OccurredAt = DateTime.UtcNow });
            return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
        }
        catch (ValidationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    /// <summary>
    /// Cập nhật thông tin học sinh theo ID
    /// </summary>
    [Authorize(Roles = "ADMIN")]
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(string id, [FromBody] UpdateStudentDto dto, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _studentService.UpdateAsync(id, dto, cancellationToken);
            _events.Publish("student.updated", new { result.Id, result.TenHocSinh, result.LopId, result.TrangThaiHoc, OccurredAt = DateTime.UtcNow });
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
    /// Xóa học sinh theo ID
    /// </summary>
    [Authorize(Roles = "ADMIN")]
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(string id, CancellationToken cancellationToken)
    {
        try
        {
            await _studentService.DeleteAsync(id, cancellationToken);
            _events.Publish("student.deleted", new { Id = id, OccurredAt = DateTime.UtcNow });
            return NoContent();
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
    /// Tra cứu danh sách phụ huynh của một học sinh
    /// </summary>
    [HttpGet("{studentId}/parents")]
    public async Task<IActionResult> GetParents(string studentId, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _studentParentService.GetParentsByStudentIdAsync(studentId, cancellationToken);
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
    /// Liên kết học sinh với phụ huynh / người giám hộ
    /// </summary>
    [Authorize(Roles = "ADMIN")]
    [HttpPost("{studentId}/parents")]
    public async Task<IActionResult> AssignParent(string studentId, [FromBody] AssignParentDto dto, CancellationToken cancellationToken)
    {
        try
        {
            var result = await _studentParentService.AssignParentAsync(studentId, dto, cancellationToken);
            _events.Publish("student.parent-linked", new { studentId, parentId = dto.ParentId, dto.QuanHe, dto.LaLienHeChinh, OccurredAt = DateTime.UtcNow });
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
    /// Xóa liên kết giữa học sinh và phụ huynh
    /// </summary>
    [Authorize(Roles = "ADMIN")]
    [HttpDelete("{studentId}/parents/{parentId}")]
    public async Task<IActionResult> RemoveParent(string studentId, string parentId, CancellationToken cancellationToken)
    {
        try
        {
            await _studentParentService.RemoveParentAsync(studentId, parentId, cancellationToken);
            _events.Publish("student.parent-unlinked", new { studentId, parentId, OccurredAt = DateTime.UtcNow });
            return NoContent();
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
}
