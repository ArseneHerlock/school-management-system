using Microsoft.AspNetCore.Mvc;
using MediatR;
using AttendanceService.Application.Commands;
using AttendanceService.Application.Queries;
using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using AttendanceService.API.Hubs;
using AttendanceService.Infrastructure.Messaging;

namespace AttendanceService.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DiemDanhController : ControllerBase
    {
        private readonly IMediator _mediator;
        private readonly IHubContext<AttendanceHub> _hubContext;
        private readonly IRabbitMQPublisher _rabbitMQPublisher;

        public DiemDanhController(
            IMediator mediator,
            IHubContext<AttendanceHub> hubContext,
            IRabbitMQPublisher rabbitMQPublisher)
        {
            _mediator = mediator;
            _hubContext = hubContext;
            _rabbitMQPublisher = rabbitMQPublisher;
        }

        // POST /api/diemdanh/den
        [HttpPost("den")]
        public async Task<IActionResult> DiemDanhDen([FromBody] CheckInCommand command)
        {
            var result = await _mediator.Send(command);

            // Publish lên RabbitMQ để các service khác lắng nghe
            _rabbitMQPublisher.PublishAttendanceEvent(new AttendanceEvent
            {
                HocSinhId = result.HocSinhId,
                TrangThai = result.TrangThai,
                Ngay = result.Ngay,
                GioDen = result.GioDen
            });

            // Push realtime qua SignalR cho frontend đang lắng nghe
            await _hubContext.Clients.All.SendAsync("DiemDanhCapNhat", new
            {
                loai = "DEN",
                hocSinhId = result.HocSinhId,
                trangThai = result.TrangThai,
                gioDen = result.GioDen?.ToString(@"hh\:mm\:ss"),
                ngay = result.Ngay.ToString("yyyy-MM-dd")
            });

            return Ok(new { Message = "Điểm danh đến thành công", DiemDanhId = result.Id });
        }

        // POST /api/diemdanh/ve
        [HttpPost("ve")]
        public async Task<IActionResult> DiemDanhVe([FromBody] CheckOutCommand command)
        {
            var success = await _mediator.Send(command);
            if (!success) return NotFound("Không tìm thấy bản ghi điểm danh đến hôm nay của học sinh này.");

            // Push realtime qua SignalR
            await _hubContext.Clients.All.SendAsync("DiemDanhCapNhat", new
            {
                loai = "VE",
                hocSinhId = command.HocSinhId,
                gioVe = DateTime.UtcNow.TimeOfDay.ToString(@"hh\:mm\:ss")
            });

            return Ok(new { Message = "Điểm danh về thành công" });
        }

        // GET /api/diemdanh/thongke/{hocSinhId}?thang=9&nam=2026
        [HttpGet("thongke/{hocSinhId:guid}")]
        public async Task<IActionResult> ThongKe(Guid hocSinhId, [FromQuery] int thang, [FromQuery] int nam)
        {
            var query = new GetStudentStatsQuery { HocSinhId = hocSinhId, Thang = thang, Nam = nam };
            var result = await _mediator.Send(query);
            return Ok(new { ThongKe = result });
        }
    }
}
