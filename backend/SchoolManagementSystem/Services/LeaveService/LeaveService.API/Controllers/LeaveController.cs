using System.Security.Claims;
using LeaveService.Application.DTOs;
using LeaveService.Domain.Entities;
using LeaveService.Domain.Enums;
using LeaveService.Infrastructure.Messaging;
using LeaveService.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace LeaveService.API.Controllers;

[ApiController, Authorize, Route("api/leaves")]
public sealed class LeaveController : ControllerBase
{
    private readonly LeaveDbContext _db;
    private readonly RabbitMqPublisher _events;

    public LeaveController(LeaveDbContext db, RabbitMqPublisher events)
    {
        _db = db;
        _events = events;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<LeaveResponse>>> Get(
        [FromQuery] string? status,
        [FromQuery] string? subjectType,
        [FromQuery] string? requesterUserId,
        [FromQuery] string? childId,
        CancellationToken ct)
    {
        var q = _db.LeaveRequests.AsNoTracking().AsQueryable();
        if (User.IsInRole("ADMIN"))
        {
            if (Guid.TryParse(requesterUserId, out var rid))
                q = q.Where(x => x.RequesterUserId == rid);
        }
        else if (User.IsInRole("GIAO_VIEN"))
        {
            q = q.Where(x => x.SubjectType == LeaveSubjectType.Child);
        }
        else if (Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var uid))
        {
            q = q.Where(x => x.RequesterUserId == uid);
        }

        if (Enum.TryParse<LeaveStatus>(status, true, out var st))
            q = q.Where(x => x.Status == st);
        if (Enum.TryParse<LeaveSubjectType>(subjectType, true, out var tp))
            q = q.Where(x => x.SubjectType == tp);
        if (!string.IsNullOrWhiteSpace(childId))
            q = q.Where(x => x.ChildId == childId);

        return Ok(await q.OrderByDescending(x => x.CreatedAtUtc)
            .Select(x => new LeaveResponse(
                x.Id,
                x.SubjectType,
                x.RequesterUserId,
                x.ChildId,
                x.FromDate,
                x.ToDate,
                x.Reason,
                x.Note,
                x.Status,
                x.ReviewerUserId,
                x.ReviewNote,
                x.CreatedAtUtc,
                x.ReviewedAtUtc))
            .ToListAsync(ct));
    }

    [HttpPost]
    [Authorize(Roles = "ADMIN,PHU_HUYNH,GIAO_VIEN")]
    public async Task<ActionResult<LeaveResponse>> Create(CreateLeaveRequest request, CancellationToken ct)
    {
        if (request.FromDate > request.ToDate)
            return BadRequest(new { message = "Ngày bắt đầu phải trước hoặc bằng ngày kết thúc." });
        if (string.IsNullOrWhiteSpace(request.Reason))
            return BadRequest(new { message = "Lý do nghỉ không được để trống." });

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!Guid.TryParse(userId, out var requester))
            return Unauthorized();

        if (User.IsInRole("PHU_HUYNH") && (request.SubjectType != LeaveSubjectType.Child || string.IsNullOrWhiteSpace(request.ChildId)))
            return BadRequest(new { message = "Phụ huynh phải gửi đơn cho một học sinh cụ thể." });
        if (User.IsInRole("GIAO_VIEN") && request.SubjectType != LeaveSubjectType.Teacher)
            return BadRequest(new { message = "Giáo viên chỉ được tạo đơn nghỉ cho chính mình." });

        var entity = new LeaveRequest
        {
            Id = Guid.NewGuid(),
            SubjectType = request.SubjectType,
            RequesterUserId = requester,
            ChildId = request.ChildId,
            FromDate = request.FromDate,
            ToDate = request.ToDate,
            Reason = request.Reason.Trim(),
            Note = request.Note?.Trim()
        };

        _db.LeaveRequests.Add(entity);
        await _db.SaveChangesAsync(ct);
        await _events.PublishAsync("created", Map(entity), ct);

        return CreatedAtAction(nameof(GetById), new { id = entity.Id }, Map(entity));
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<LeaveResponse>> GetById(Guid id, CancellationToken ct)
    {
        var x = await _db.LeaveRequests.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, ct);
        if (x is null) return NotFound();

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var isRequester = x.RequesterUserId.ToString() == userId;
        var isAdmin = User.IsInRole("ADMIN");
        var isTeacherViewingChild = User.IsInRole("GIAO_VIEN") && x.SubjectType == LeaveSubjectType.Child;

        if (!isAdmin && !isRequester && !isTeacherViewingChild)
        {
            return Forbid();
        }

        return Ok(Map(x));
    }

    [HttpPut("{id:guid}/review"), Authorize(Roles = "ADMIN,GIAO_VIEN")]
    public async Task<ActionResult<LeaveResponse>> Review(Guid id, ReviewLeaveRequest request, CancellationToken ct)
    {
        var x = await _db.LeaveRequests.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (x is null) return NotFound();
        if (User.IsInRole("GIAO_VIEN") && x.SubjectType != LeaveSubjectType.Child) return Forbid();

        x.Status = request.Approve ? LeaveStatus.Approved : LeaveStatus.Rejected;
        x.ReviewNote = request.Note?.Trim();
        x.ReviewedAtUtc = DateTime.UtcNow;
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var reviewer);
        x.ReviewerUserId = reviewer;

        await _db.SaveChangesAsync(ct);
        await _events.PublishAsync(request.Approve ? "approved" : "rejected", Map(x), ct);
        return Ok(Map(x));
    }

    [HttpPut("{id:guid}/cancel")]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct)
    {
        var x = await _db.LeaveRequests.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (x is null) return NotFound();

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var isRequester = x.RequesterUserId.ToString() == userId;
        var isAdmin = User.IsInRole("ADMIN");

        if (!isAdmin && !isRequester) return Forbid();
        if (x.Status != LeaveStatus.Pending)
            return BadRequest(new { message = "Chỉ có thể hủy đơn đang chờ duyệt." });

        x.Status = LeaveStatus.Cancelled;
        await _db.SaveChangesAsync(ct);
        await _events.PublishAsync("cancelled", Map(x), ct);
        return Ok(Map(x));
    }

    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var x = await _db.LeaveRequests.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (x is null) return NotFound();

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        var isRequester = x.RequesterUserId.ToString() == userId;
        var isAdmin = User.IsInRole("ADMIN");

        if (!isAdmin && !isRequester) return Forbid();
        if (x.Status != LeaveStatus.Pending)
            return BadRequest(new { message = "Chỉ có thể xóa hoặc hủy đơn đang chờ duyệt." });

        _db.LeaveRequests.Remove(x);
        await _db.SaveChangesAsync(ct);
        await _events.PublishAsync("cancelled", Map(x), ct);
        return NoContent();
    }

    private static LeaveResponse Map(LeaveRequest x) => new(
        x.Id,
        x.SubjectType,
        x.RequesterUserId,
        x.ChildId,
        x.FromDate,
        x.ToDate,
        x.Reason,
        x.Note,
        x.Status,
        x.ReviewerUserId,
        x.ReviewNote,
        x.CreatedAtUtc,
        x.ReviewedAtUtc);
}
