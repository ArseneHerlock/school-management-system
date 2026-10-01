using HealthService.Application.Commands;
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

        /// <summary>
        /// Nhập hoặc cập nhật chỉ số sức khỏe cho 1 học sinh (upsert theo ngày đo).
        /// Yêu cầu quyền ADMIN (giáo viên/admin nhập liệu).
        /// </summary>
        [HttpPost]
        [Authorize(Roles = "ADMIN")]
        public async Task<IActionResult> NhapChiSo([FromBody] NhapChiSoCommand command)
        {
            var result = await _mediator.Send(command);
            return Ok(result);
        }

        /// <summary>
        /// Nhập chỉ số hàng loạt cho cả lớp trong 1 request
        /// (tương ứng nút "Lưu chỉ số cả lớp" trên UI giáo viên).
        /// Yêu cầu quyền ADMIN.
        /// </summary>
        [HttpPost("hang-loat")]
        [Authorize(Roles = "ADMIN")]
        public async Task<IActionResult> NhapHangLoat([FromBody] NhapHangLoatCommand command)
        {
            var result = await _mediator.Send(command);
            return Ok(result);
        }

        /// <summary>
        /// Lấy lịch sử chỉ số sức khỏe của 1 học sinh, sắp xếp từ mới nhất đến cũ nhất.
        /// Query param: ?nam=2026 để lọc theo năm học.
        /// </summary>
        [HttpGet("lich-su/{hocSinhId:guid}")]
        public async Task<IActionResult> LichSu(Guid hocSinhId, [FromQuery] int? nam)
        {
            var result = await _mediator.Send(new GetChiSoByHocSinhQuery
            {
                HocSinhId = hocSinhId,
                NamHoc    = nam
            });
            return Ok(result);
        }

        /// <summary>
        /// Lấy chỉ số sức khỏe của nhiều học sinh trong cùng 1 ngày
        /// (tương ứng tab "Theo dõi" trên UI giáo viên).
        /// </summary>
        [HttpPost("ca-lop")]
        public async Task<IActionResult> CaLop([FromBody] GetChiSoTheoCaLopQuery query)
        {
            var result = await _mediator.Send(query);
            return Ok(result);
        }

        /// <summary>
        /// Tính BMI và phân loại theo chuẩn WHO cho cả lớp trong 1 ngày.
        /// Chỉ tính được cho bé đã có đủ cân nặng + chiều cao.
        ///
        /// Bảng phân loại (WHO):
        ///   BMI &lt; 18.5            → Cân nặng thấp (gầy)
        ///   18.5 – 24.9           → Bình thường
        ///   25.0 – 29.9           → Tiền béo phì (Thừa cân)
        ///   30.0 – 34.9           → Béo phì độ I
        ///   35.0 – 39.9           → Béo phì độ II
        ///   ≥ 40                  → Béo phì độ III
        /// </summary>
        [HttpPost("bmi")]
        public async Task<IActionResult> PhanLoaiBmi([FromBody] GetBmiCaLopQuery query)
        {
            var result = await _mediator.Send(query);
            return Ok(result);
        }
    }
}
