using HealthService.Application.Commands;
using HealthService.Application.DTOs;
using HealthService.Application.Queries;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HealthService.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class SucKhoeController : ControllerBase
    {
        private readonly IMediator _mediator;
        public SucKhoeController(IMediator mediator) => _mediator = mediator;

        /// <summary>Nhập chỉ số 1 học sinh (upsert theo ngày).</summary>
        [HttpPost]
        [Authorize(Roles = "ADMIN")]
        public async Task<IActionResult> NhapChiSo([FromBody] NhapChiSoCommand command)
        {
            var result = await _mediator.Send(command);
            return Ok(result);
        }

        /// <summary>Nhập hàng loạt cho cả lớp trong 1 request.</summary>
        [HttpPost("hang-loat")]
        [Authorize(Roles = "ADMIN")]
        public async Task<IActionResult> NhapHangLoat([FromBody] NhapHangLoatCommand command)
        {
            var result = await _mediator.Send(command);
            return Ok(result);
        }

        /// <summary>Lấy lịch sử chỉ số của 1 học sinh.</summary>
        [HttpGet("lich-su/{hocSinhId:guid}")]
        public async Task<IActionResult> LichSu(Guid hocSinhId, [FromQuery] int? nam)
        {
            var result = await _mediator.Send(new GetChiSoByHocSinhQuery { HocSinhId = hocSinhId, NamHoc = nam });
            return Ok(result);
        }

        /// <summary>Lấy chỉ số cả lớp trong 1 ngày (tab "Theo dõi").</summary>
        [HttpPost("ca-lop")]
        public async Task<IActionResult> CaLop([FromBody] GetChiSoTheoCaLopQuery query)
        {
            var result = await _mediator.Send(query);
            return Ok(result);
        }

        /// <summary>Phân nhóm FCM theo cân nặng (tab "Phân nhóm FCM").</summary>
        [HttpPost("phan-nhom-fcm")]
        public async Task<IActionResult> PhanNhomFcm([FromBody] GetPhanNhomFcmQuery query)
        {
            var result = await _mediator.Send(query);
            return Ok(result);
        }
    }
}
