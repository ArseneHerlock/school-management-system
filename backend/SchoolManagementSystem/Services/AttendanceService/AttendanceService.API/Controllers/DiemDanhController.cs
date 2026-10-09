using AttendanceService.API.Hubs;
using AttendanceService.Application.Commands;
using AttendanceService.Application.Queries;
using AttendanceService.Infrastructure.Data;
using AttendanceService.Infrastructure.Messaging;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace AttendanceService.API.Controllers;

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

    [Authorize(Roles = "ADMIN,GIAO_VIEN")]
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

    [Authorize(Roles = "ADMIN,GIAO_VIEN")]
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
            gioVe = DateTime.UtcNow.TimeOfDay.ToString(@"hh\:mm\:ss")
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
            : DateTime.UtcNow.Date;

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
            : DateTime.UtcNow.Date;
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
