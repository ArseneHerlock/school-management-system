using AttendanceService.API.Hubs;
using AttendanceService.Application.Commands;
using AttendanceService.Application.Queries;
using AttendanceService.Domain.Entities;
using AttendanceService.Infrastructure.Data;
using AttendanceService.Infrastructure.Messaging;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace AttendanceService.API.Controllers;

public sealed record CreateDiemDanhRequest(
    Guid HocSinhId,
    DateTime Ngay,
    string TrangThai,
    TimeSpan? GioDen = null,
    TimeSpan? GioVe = null);

public sealed record UpdateDiemDanhRequest(
    string? TrangThai = null,
    TimeSpan? GioDen = null,
    TimeSpan? GioVe = null,
    DateTime? Ngay = null);

[ApiController]
[Authorize]
[Route("api/[controller]")]
public class DiemDanhController : ControllerBase
{
    private readonly IMediator _mediator;
    private readonly IHubContext<AttendanceHub> _hubContext;
    private readonly IRabbitMQPublisher _rabbitMQPublisher;
    private readonly AttendanceDbContext _dbContext;

    public DiemDanhController(
        IMediator mediator,
        IHubContext<AttendanceHub> hubContext,
        IRabbitMQPublisher rabbitMQPublisher,
        AttendanceDbContext dbContext)
    {
        _mediator = mediator;
        _hubContext = hubContext;
        _rabbitMQPublisher = rabbitMQPublisher;
        _dbContext = dbContext;
    }

    /// <summary>
    /// Danh sách điểm danh với bộ lọc linh hoạt theo ngày, tháng/năm và phân trang mở rộng.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] Guid? hocSinhId,
        [FromQuery] DateTime? date,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        [FromQuery] int? month,
        [FromQuery] int? year,
        [FromQuery] string? trangThai,
        [FromQuery] bool all = false,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 5000,
        CancellationToken cancellationToken = default)
    {
        if (page < 1) page = 1;
        if (pageSize < 1 || pageSize > 50000) pageSize = 5000;

        var query = _dbContext.DiemDanhs.AsNoTracking().AsQueryable();

        if (hocSinhId.HasValue)
        {
            query = query.Where(x => x.HocSinhId == hocSinhId.Value);
        }

        if (date.HasValue)
        {
            var targetDate = DateTime.SpecifyKind(date.Value.Date, DateTimeKind.Utc);
            query = query.Where(x => x.Ngay.Date == targetDate);
        }
        else if (month.HasValue && year.HasValue && month.Value >= 1 && month.Value <= 12)
        {
            var startOfMonth = new DateTime(year.Value, month.Value, 1, 0, 0, 0, DateTimeKind.Utc);
            var startOfNextMonth = startOfMonth.AddMonths(1);
            query = query.Where(x => x.Ngay >= startOfMonth && x.Ngay < startOfNextMonth);
        }
        else if (year.HasValue)
        {
            var startOfYear = new DateTime(year.Value, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var startOfNextYear = startOfYear.AddYears(1);
            query = query.Where(x => x.Ngay >= startOfYear && x.Ngay < startOfNextYear);
        }
        else
        {
            if (from.HasValue)
            {
                var fromUtc = DateTime.SpecifyKind(from.Value.Date, DateTimeKind.Utc);
                query = query.Where(x => x.Ngay >= fromUtc);
            }
            if (to.HasValue)
            {
                var toExclusive = DateTime.SpecifyKind(to.Value.Date.AddDays(1), DateTimeKind.Utc);
                query = query.Where(x => x.Ngay < toExclusive);
            }
        }

        if (!string.IsNullOrWhiteSpace(trangThai))
        {
            query = query.Where(x => x.TrangThai == trangThai);
        }

        var totalItems = await query.CountAsync(cancellationToken);
        var orderedQuery = query
            .OrderByDescending(x => x.Ngay)
            .ThenByDescending(x => x.GioDen);

        var pagedQuery = all
            ? orderedQuery
            : orderedQuery.Skip((page - 1) * pageSize).Take(pageSize);

        var items = await pagedQuery
            .Select(x => new
            {
                x.Id,
                x.HocSinhId,
                x.TrangThai,
                x.GioDen,
                x.GioVe,
                ngay = x.Ngay.ToString("yyyy-MM-dd")
            })
            .ToListAsync(cancellationToken);

        return Ok(new
        {
            page,
            pageSize = all ? totalItems : pageSize,
            totalItems,
            totalPages = all || pageSize <= 0 ? 1 : (int)Math.Ceiling((double)totalItems / pageSize),
            data = items
        });
    }

    /// <summary>
    /// Lấy chi tiết bản ghi điểm danh theo ID.
    /// </summary>
    [HttpGet("{id:guid}")]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var record = await _dbContext.DiemDanhs.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (record is null)
        {
            return NotFound(new { message = $"Không tìm thấy bản ghi điểm danh với ID {id}." });
        }

        return Ok(new
        {
            record.Id,
            record.HocSinhId,
            record.TrangThai,
            record.GioDen,
            record.GioVe,
            ngay = record.Ngay.ToString("yyyy-MM-dd")
        });
    }

    /// <summary>
    /// Tạo mới bản ghi điểm danh thủ công (Chỉ GIAO_VIEN).
    /// </summary>
    [HttpPost]
    [Authorize(Roles = "GIAO_VIEN")]
    public async Task<IActionResult> Create(
        [FromBody] CreateDiemDanhRequest request,
        CancellationToken cancellationToken)
    {
        if (request.HocSinhId == Guid.Empty)
        {
            return BadRequest(new { message = "HocSinhId không được để trống." });
        }

        if (string.IsNullOrWhiteSpace(request.TrangThai))
        {
            return BadRequest(new { message = "Trạng thái điểm danh không được để trống." });
        }

        var utcDate = DateTime.SpecifyKind(request.Ngay.Date, DateTimeKind.Utc);

        var entity = new DiemDanh
        {
            Id = Guid.NewGuid(),
            HocSinhId = request.HocSinhId,
            Ngay = utcDate,
            TrangThai = request.TrangThai.Trim(),
            GioDen = request.GioDen,
            GioVe = request.GioVe
        };

        _dbContext.DiemDanhs.Add(entity);
        await _dbContext.SaveChangesAsync(cancellationToken);

        _rabbitMQPublisher.PublishAttendanceEvent(new AttendanceEvent
        {
            HocSinhId = entity.HocSinhId,
            TrangThai = entity.TrangThai,
            Ngay = entity.Ngay,
            GioDen = entity.GioDen,
            GioVe = entity.GioVe
        });

        await _hubContext.Clients.All.SendAsync("DiemDanhCapNhat", new
        {
            loai = "TAO_MOI",
            hocSinhId = entity.HocSinhId,
            trangThai = entity.TrangThai,
            gioDen = entity.GioDen?.ToString(@"hh\:mm\:ss"),
            gioVe = entity.GioVe?.ToString(@"hh\:mm\:ss"),
            ngay = entity.Ngay.ToString("yyyy-MM-dd")
        }, cancellationToken);

        return CreatedAtAction(nameof(GetById), new { id = entity.Id }, new
        {
            entity.Id,
            entity.HocSinhId,
            entity.TrangThai,
            entity.GioDen,
            entity.GioVe,
            ngay = entity.Ngay.ToString("yyyy-MM-dd")
        });
    }

    /// <summary>
    /// Cập nhật bản ghi điểm danh (Chỉ GIAO_VIEN).
    /// </summary>
    [HttpPut("{id:guid}")]
    [Authorize(Roles = "GIAO_VIEN")]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateDiemDanhRequest request,
        CancellationToken cancellationToken)
    {
        var record = await _dbContext.DiemDanhs
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (record is null)
        {
            return NotFound(new { message = $"Không tìm thấy bản ghi điểm danh với ID {id}." });
        }

        if (!string.IsNullOrWhiteSpace(request.TrangThai))
        {
            record.TrangThai = request.TrangThai.Trim();
        }

        if (request.GioDen.HasValue)
        {
            record.GioDen = request.GioDen.Value;
        }

        if (request.GioVe.HasValue)
        {
            record.GioVe = request.GioVe.Value;
        }

        if (request.Ngay.HasValue)
        {
            record.Ngay = DateTime.SpecifyKind(request.Ngay.Value.Date, DateTimeKind.Utc);
        }

        await _dbContext.SaveChangesAsync(cancellationToken);

        await _rabbitMQPublisher.PublishAsync("attendance.updated", new
        {
            id = record.Id,
            hocSinhId = record.HocSinhId,
            trangThai = record.TrangThai,
            ngay = record.Ngay,
            gioDen = record.GioDen,
            gioVe = record.GioVe
        }, cancellationToken);

        await _hubContext.Clients.All.SendAsync("DiemDanhCapNhat", new
        {
            loai = "CAP_NHAT",
            hocSinhId = record.HocSinhId,
            trangThai = record.TrangThai,
            gioDen = record.GioDen?.ToString(@"hh\:mm\:ss"),
            gioVe = record.GioVe?.ToString(@"hh\:mm\:ss"),
            ngay = record.Ngay.ToString("yyyy-MM-dd")
        }, cancellationToken);

        return Ok(new
        {
            record.Id,
            record.HocSinhId,
            record.TrangThai,
            record.GioDen,
            record.GioVe,
            ngay = record.Ngay.ToString("yyyy-MM-dd")
        });
    }

    /// <summary>
    /// Xóa bản ghi điểm danh (Chỉ GIAO_VIEN).
    /// </summary>
    [HttpDelete("{id:guid}")]
    [Authorize(Roles = "GIAO_VIEN")]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var record = await _dbContext.DiemDanhs
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

        if (record is null)
        {
            return NotFound(new { message = $"Không tìm thấy bản ghi điểm danh với ID {id}." });
        }

        _dbContext.DiemDanhs.Remove(record);
        await _dbContext.SaveChangesAsync(cancellationToken);

        await _rabbitMQPublisher.PublishAsync("attendance.deleted", new
        {
            id = record.Id,
            hocSinhId = record.HocSinhId,
            ngay = record.Ngay
        }, cancellationToken);

        return NoContent();
    }

    [Authorize(Roles = "GIAO_VIEN")]
    [HttpPost("den")]
    public async Task<IActionResult> DiemDanhDen(
        [FromBody] CheckInCommand command,
        CancellationToken cancellationToken)
    {
        var result = await _mediator.Send(command, cancellationToken);

        _rabbitMQPublisher.PublishAttendanceEvent(new AttendanceEvent
        {
            HocSinhId = result.HocSinhId,
            TrangThai = result.TrangThai,
            Ngay = result.Ngay,
            GioDen = result.GioDen
        });

        await _hubContext.Clients.All.SendAsync("DiemDanhCapNhat", new
        {
            loai = "DEN",
            hocSinhId = result.HocSinhId,
            trangThai = result.TrangThai,
            gioDen = result.GioDen?.ToString(@"hh\:mm\:ss"),
            ngay = result.Ngay.ToString("yyyy-MM-dd")
        }, cancellationToken);

        return Ok(new
        {
            Message = "Điểm danh đến thành công",
            DiemDanhId = result.Id
        });
    }

    [Authorize(Roles = "GIAO_VIEN")]
    [HttpPost("ve")]
    public async Task<IActionResult> DiemDanhVe(
        [FromBody] CheckOutCommand command,
        CancellationToken cancellationToken)
    {
        var success = await _mediator.Send(command, cancellationToken);
        if (!success)
        {
            return NotFound("Không tìm thấy bản ghi điểm danh đến hôm nay của học sinh này.");
        }

        await _hubContext.Clients.All.SendAsync("DiemDanhCapNhat", new
        {
            loai = "VE",
            hocSinhId = command.HocSinhId,
            gioVe = AttendanceService.Application.Common.VietnamTime.Now.TimeOfDay.ToString(@"hh\:mm\:ss")
        }, cancellationToken);

        return Ok(new { Message = "Điểm danh về thành công" });
    }

    /// <summary>
    /// Lấy toàn bộ bản ghi điểm danh trong ngày (Bulk API để tối ưu frontend).
    /// </summary>
    [HttpGet("today/all")]
    public async Task<IActionResult> GetAllToday([FromQuery] DateTime? date, CancellationToken cancellationToken)
    {
        var today = date.HasValue
            ? DateTime.SpecifyKind(date.Value.Date, DateTimeKind.Utc)
            : DateTime.SpecifyKind(AttendanceService.Application.Common.VietnamTime.Now.Date, DateTimeKind.Utc);

        var records = await _dbContext.DiemDanhs
            .AsNoTracking()
            .Where(x => x.Ngay.Date == today)
            .ToListAsync(cancellationToken);

        return Ok(records.Select(x => new
        {
            x.Id,
            x.HocSinhId,
            x.TrangThai,
            x.GioDen,
            x.GioVe,
            ngay = x.Ngay.ToString("yyyy-MM-dd")
        }));
    }

    /// <summary>
    /// Lấy bản ghi điểm danh của học sinh trong ngày hiện tại.
    /// </summary>
    [HttpGet("today/{hocSinhId:guid}")]
    public async Task<IActionResult> Today(Guid hocSinhId, [FromQuery] DateTime? date, CancellationToken cancellationToken)
    {
        var today = date.HasValue
            ? DateTime.SpecifyKind(date.Value.Date, DateTimeKind.Utc)
            : DateTime.SpecifyKind(AttendanceService.Application.Common.VietnamTime.Now.Date, DateTimeKind.Utc);
        var record = await _dbContext.DiemDanhs
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.HocSinhId == hocSinhId && x.Ngay.Date == today,
                cancellationToken);

        if (record is null)
        {
            return Ok(new
            {
                ngay = today.ToString("yyyy-MM-dd"),
                coBanGhi = false,
                data = (object?)null
            });
        }

        return Ok(new
        {
            ngay = today.ToString("yyyy-MM-dd"),
            coBanGhi = true,
            data = new
            {
                record.Id,
                record.HocSinhId,
                record.TrangThai,
                record.GioDen,
                record.GioVe
            }
        });
    }

    /// <summary>
    /// Lấy toàn bộ lịch sử điểm danh của học sinh trong khoảng thời gian.
    /// Nếu không truyền from/to thì lấy toàn bộ lịch sử.
    /// </summary>
    [HttpGet("history/{hocSinhId:guid}")]
    public async Task<IActionResult> History(
        Guid hocSinhId,
        [FromQuery] DateTime? from,
        [FromQuery] DateTime? to,
        CancellationToken cancellationToken)
    {
        if (from.HasValue && to.HasValue && from.Value.Date > to.Value.Date)
        {
            return BadRequest(new { message = "Ngày bắt đầu không được lớn hơn ngày kết thúc." });
        }

        var query = _dbContext.DiemDanhs
            .AsNoTracking()
            .Where(x => x.HocSinhId == hocSinhId);

        if (from.HasValue)
        {
            var fromDate = DateTime.SpecifyKind(from.Value.Date, DateTimeKind.Utc);
            query = query.Where(x => x.Ngay >= fromDate);
        }

        if (to.HasValue)
        {
            var toExclusive = DateTime.SpecifyKind(to.Value.Date.AddDays(1), DateTimeKind.Utc);
            query = query.Where(x => x.Ngay < toExclusive);
        }

        var records = await query
            .OrderByDescending(x => x.Ngay)
            .ThenByDescending(x => x.GioDen)
            .ToListAsync(cancellationToken);

        // Tương thích với các bản ghi trùng đã phát sinh trước khi cơ chế cập nhật
        // một bản ghi mỗi học sinh mỗi ngày được áp dụng.
        var latestPerDay = records
            .GroupBy(x => x.Ngay.Date)
            .Select(group => group.First())
            .ToList();

        return Ok(new
        {
            hocSinhId,
            from = from?.Date.ToString("yyyy-MM-dd"),
            to = to?.Date.ToString("yyyy-MM-dd"),
            total = latestPerDay.Count,
            data = latestPerDay.Select(x => new
            {
                x.Id,
                x.HocSinhId,
                x.Ngay,
                x.TrangThai,
                x.GioDen,
                x.GioVe
            })
        });
    }

    /// <summary>
    /// Lấy thống kê điểm danh theo tháng với dữ liệu có cấu trúc để frontend sử dụng.
    /// </summary>
    [HttpGet("monthly/{hocSinhId:guid}")]
    public async Task<IActionResult> Monthly(
        Guid hocSinhId,
        [FromQuery] int thang,
        [FromQuery] int nam,
        CancellationToken cancellationToken)
    {
        if (thang is < 1 or > 12)
        {
            return BadRequest(new { message = "Tháng phải nằm trong khoảng từ 1 đến 12." });
        }

        if (nam < 1 || nam > 9999)
        {
            return BadRequest(new { message = "Năm không hợp lệ." });
        }

        var records = await _dbContext.DiemDanhs
            .AsNoTracking()
            .Where(x =>
                x.HocSinhId == hocSinhId &&
                x.Ngay.Year == nam &&
                x.Ngay.Month == thang)
            .OrderBy(x => x.Ngay)
            .ToListAsync(cancellationToken);

        var coMat = records.Count(x => x.TrangThai == "Có mặt");
        var vangMat = records.Count(x => x.TrangThai != "Có mặt");
        var coGioDen = records.Count(x => x.GioDen.HasValue);
        var coGioVe = records.Count(x => x.GioVe.HasValue);

        return Ok(new
        {
            hocSinhId,
            thang,
            nam,
            tongNgayCoBanGhi = records.Count,
            coMat,
            vangMat,
            coGioDen,
            coGioVe,
            data = records.Select(x => new
            {
                x.Id,
                x.HocSinhId,
                x.Ngay,
                x.TrangThai,
                x.GioDen,
                x.GioVe
            })
        });
    }

    /// <summary>
    /// Giữ API thống kê cũ để tương thích frontend hiện tại.
    /// </summary>
    [HttpGet("thongke/{hocSinhId:guid}")]
    public async Task<IActionResult> ThongKe(
        Guid hocSinhId,
        [FromQuery] int thang,
        [FromQuery] int nam,
        CancellationToken cancellationToken)
    {
        if (thang is < 1 or > 12)
        {
            return BadRequest(new { message = "Tháng phải nằm trong khoảng từ 1 đến 12." });
        }

        if (nam < 1 || nam > 9999)
        {
            return BadRequest(new { message = "Năm không hợp lệ." });
        }

        var query = new GetStudentStatsQuery
        {
            HocSinhId = hocSinhId,
            Thang = thang,
            Nam = nam
        };

        var result = await _mediator.Send(query, cancellationToken);
        return Ok(new { ThongKe = result });
    }
}
