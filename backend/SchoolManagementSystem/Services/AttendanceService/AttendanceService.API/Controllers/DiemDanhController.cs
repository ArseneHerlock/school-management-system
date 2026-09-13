using Microsoft.AspNetCore.Mvc;
using MediatR;
using AttendanceService.Application.Commands;
using AttendanceService.Application.Queries;
using System;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authorization;

namespace AttendanceService.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    // [Authorize] // Bật lên khi tích hợp Auth hoàn chỉnh
    public class DiemDanhController : ControllerBase
    {
        private readonly IMediator _mediator;

        public DiemDanhController(IMediator mediator)
        {
            _mediator = mediator;
        }

        // POST /api/diemdanh/den
        [HttpPost("den")]
        public async Task<IActionResult> DiemDanhDen([FromBody] CheckInCommand command)
        {
            var id = await _mediator.Send(command);
            return Ok(new { Message = "Điểm danh đến thành công", DiemDanhId = id });
        }

        // POST /api/diemdanh/ve
        [HttpPost("ve")]
        public async Task<IActionResult> DiemDanhVe([FromBody] CheckOutCommand command)
        {
            var success = await _mediator.Send(command);
            if (!success) return NotFound("Không tìm thấy bản ghi điểm danh đến hôm nay của học sinh này.");
            return Ok(new { Message = "Điểm danh về thành công" });
        }

        // GET /api/diemdanh/thongke/123?thang=9&nam=2026
        [HttpGet("thongke/{hocSinhId:guid}")]
        public async Task<IActionResult> ThongKe(Guid hocSinhId, [FromQuery] int thang, [FromQuery] int nam)
        {
            var query = new GetStudentStatsQuery { HocSinhId = hocSinhId, Thang = thang, Nam = nam };
            var result = await _mediator.Send(query);
            return Ok(new { ThongKe = result });
        }
    }
}
